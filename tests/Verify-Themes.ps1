param(
    [string]$Executable = "$PSScriptRoot\..\DiscordQuestLauncher.exe",
    [string]$OutputDir = "$env:TEMP\DiscordQuestLauncher-theme-check"
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path $Executable))
$formType = $assembly.GetType('DiscordQuestLauncher.MainForm')
$paletteType = $assembly.GetType('DiscordQuestLauncher.ThemePalette')
$instanceFlags = [Reflection.BindingFlags]'Instance,NonPublic'
$staticFlags = [Reflection.BindingFlags]'Static,NonPublic'
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
$settingsPath = Join-Path $OutputDir 'theme.txt'
$form = [Activator]::CreateInstance($formType, [object[]]@(,[string[]]@('Aniimo','Delta Force','War Thunder','Dragonheir: Silent Gods')))
function Field($name) { ,$formType.GetField($name,$instanceFlags).GetValue($form) }
try {
    $formType.GetField('themePath',$instanceFlags).SetValue($form,$settingsPath)
    $json = '[{"id":"1","name":"Aniimo","executables":[{"name":"aniimo.exe","os":"win32"}]},{"id":"2","name":"Delta Force","executables":[{"name":"win64/deltaforceclient-win64-shipping.exe","os":"win32"}]},{"id":"3","name":"War Thunder","executables":[{"name":"aces.exe","os":"win32"}]},{"id":"4","name":"Dragonheir: Silent Gods","executables":[{"name":"dragonheir silent gods/dragonheir.exe","os":"win32"}]}]'
    $games = $formType.GetMethod('ParseGames',$staticFlags).Invoke($null,[object[]]@($json))
    (Field 'allGames').AddRange($games)
    $formType.GetMethod('ApplyFilter',$instanceFlags).Invoke($form,@())
    $formType.GetMethod('LoadStartupQueue',$instanceFlags).Invoke($form,@())
    (Field 'gameList').SelectedIndex = 0
    (Field 'queueList').SelectedIndex = 0
    (Field 'statusLabel').Text = 'Ready. Four quests queued for 17 minutes each.'
    (Field 'progress').Value = 350
    $before = @((Field 'queue') | ForEach-Object { $_.ToString() }) -join '|'
    $form.ShowInTaskbar = $false
    $form.StartPosition = 'Manual'
    $form.Location = New-Object Drawing.Point(-30000,-30000)
    # Keep the fixture offline: detach only the catalog-loading Shown handler.
    $eventKey = [System.Windows.Forms.Form].GetField('EVENT_SHOWN', [Reflection.BindingFlags]'Static,NonPublic').GetValue($null)
    $events = [System.ComponentModel.Component].GetProperty('Events', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($form,$null)
    $events.RemoveHandler($eventKey, $events[$eventKey])
    $form.Show()
    foreach ($theme in @('Light','Ash','Dark','Onyx')) {
        (Field 'themeBox').SelectedItem = $theme
        if ([IO.File]::ReadAllText($settingsPath) -ne $theme) { throw 'Theme was not saved' }
        if ($paletteType.GetMethod('LoadName').Invoke($null,@([string]$settingsPath)) -ne $theme) { throw 'Theme did not reload' }
        if ((@((Field 'queue') | ForEach-Object { $_.ToString() }) -join '|') -ne $before) { throw 'Theme changed the queue' }
        if ((Field 'minutesBox').Value -ne 17 -or (Field 'progress').Value -ne 350) { throw 'Theme changed quest state' }
        foreach ($size in @(@(1440,940),@(1100,740))) {
            $form.Size = New-Object Drawing.Size($size[0],$size[1])
            $bitmap = New-Object Drawing.Bitmap($form.Width,$form.Height)
            try {
                $form.DrawToBitmap($bitmap,(New-Object Drawing.Rectangle(0,0,$form.Width,$form.Height)))
                $bitmap.Save((Join-Path $OutputDir "$theme-$($size[0]).png"))
            } finally { $bitmap.Dispose() }
        }
        "$theme passed: saved, reloaded, queue preserved, rendered at both sizes."
    }
    [IO.File]::WriteAllText($settingsPath,'invalid theme')
    if ($paletteType.GetMethod('LoadName').Invoke($null,@([string]$settingsPath)) -ne 'Dark') { throw 'Invalid setting should default to Dark' }
    if ($paletteType.GetMethod('LoadName').Invoke($null,@([string](Join-Path $OutputDir 'missing.txt'))) -ne 'Dark') { throw 'Missing setting should default to Dark' }
    $items = Field 'queue'
    $stateType = $assembly.GetType('DiscordQuestLauncher.QuestState')
    $items[0].Game.Name = 'Where Winds Meet'
    $items[1].Game.Name = 'NTE'
    $items[0].State = [Enum]::Parse($stateType, 'Running')
    $items[0].Elapsed = [TimeSpan]::FromMinutes(8.5)
    $formType.GetMethod('RefreshQueue',$instanceFlags).Invoke($form,@())
    if ($items[0].StatusText -ne 'Playing · 8:30 remaining') { throw 'Active card has incorrect countdown' }
    if ($items[0].Fraction -ne 0.5) { throw 'Active progress should be halfway' }
    if ($items[1].StatusText -ne 'Next in queue') { throw 'Second game should be next' }
    if ($items[2].StatusText -ne 'Waiting in queue') { throw 'Later game should be waiting' }
    (Field 'statusLabel').Text = 'Preview: local session progress'
    $formType.GetMethod('ToggleRunningUi',$instanceFlags).Invoke($form,@($true))
    (Field 'progress').Value = 500
    foreach ($theme in @('Dark','Light')) {
        (Field 'themeBox').SelectedItem = $theme
        $form.Size = New-Object Drawing.Size(1440,940)
        $bitmap = New-Object Drawing.Bitmap($form.Width,$form.Height)
        try {
            $form.DrawToBitmap($bitmap,(New-Object Drawing.Rectangle(0,0,$form.Width,$form.Height)))
            $bitmap.Save((Join-Path $OutputDir "$theme-active.png"))
        } finally { $bitmap.Dispose() }
    }
    $items[0].State = [Enum]::Parse($stateType, 'Completed')
    $items[1].State = [Enum]::Parse($stateType, 'Starting')
    $formType.GetMethod('RefreshQueue',$instanceFlags).Invoke($form,@())
    if ($items[0].StatusText -ne 'Run complete' -or $items[2].StatusText -ne 'Next in queue') { throw 'Queue did not advance correctly' }
    $items[1].State = [Enum]::Parse($stateType, 'Stopped')
    if ($items[1].StatusText -ne 'Stopped · ready to retry') { throw 'Cancelled game must not look completed' }
    $items[1].State = [Enum]::Parse($stateType, 'Failed')
    if ($items[1].StatusText -ne 'Needs attention · see activity log') { throw 'Failed game must not look completed' }
    'Queue cards passed: countdown, progress, next game, completion, stop and failure.'
    # Exercise the actual pointer and keyboard handlers, then check runner order.
    $list = Field 'queueList'
    $listType = $list.GetType()
    $formType.GetField('running',$instanceFlags).SetValue($form,$false)
    foreach ($item in $items) { $item.State = [Enum]::Parse($stateType,'Waiting'); $item.Elapsed = [TimeSpan]::Zero }
    $formType.GetMethod('RefreshQueue',$instanceFlags).Invoke($form,@())
    $list.TopIndex = 0
    function MouseEvent($method, $x, $y) {
        $event = New-Object Windows.Forms.MouseEventArgs([Windows.Forms.MouseButtons]::Left,1,$x,$y,0)
        $listType.GetMethod($method,$instanceFlags).Invoke($list,[object[]]@($event.PSObject.BaseObject))
    }
    Add-Type -TypeDefinition 'using System; using System.Runtime.InteropServices; public static class QueueMouse { [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l); }'
    [void][QueueMouse]::SendMessage($list.Handle, 0x0201, [IntPtr]1, [IntPtr]((20 -shl 16) -bor 15))
    MouseEvent 'OnMouseMove' 15 240
    # Native ListBox releases capture before MouseUp; test the message route,
    # not just a direct call to the managed event handler.
    [void][QueueMouse]::SendMessage($list.Handle, 0x0202, [IntPtr]::Zero, [IntPtr]((240 -shl 16) -bor 15))
    if (($items | ForEach-Object { $_.Game.Id }) -join ',' -ne '2,3,4,1') { throw 'Dragging first game to the bottom did not change queue order' }
    $next = $formType.GetMethod('NextQueuedItem',$instanceFlags).Invoke($form,@())
    if ($next.Game.Id -ne '2' -or $next.StatusText -ne 'Next in queue') { throw 'Runner and visible next item disagree after drag' }
    $key = New-Object Windows.Forms.KeyEventArgs([Windows.Forms.Keys]::Alt -bor [Windows.Forms.Keys]::Up)
    $listType.GetMethod('OnKeyDown',$instanceFlags).Invoke($list,[object[]]@($key.PSObject.BaseObject))
    if (($items | ForEach-Object { $_.Game.Id }) -join ',' -ne '2,3,1,4') { throw 'Keyboard move did not reorder selected game' }
    $formType.GetField('running',$instanceFlags).SetValue($form,$true)
    $items[0].State = [Enum]::Parse($stateType,'Running')
    $formType.GetMethod('MoveQueueItem',$instanceFlags).Invoke($form,@(3,1))
    if (($items | ForEach-Object { $_.Game.Id }) -join ',' -ne '2,4,3,1') { throw 'Pending reorder during a run failed' }
    if ($formType.GetMethod('NextQueuedItem',$instanceFlags).Invoke($form,@()).Game.Id -ne '4') { throw 'Runner used a stale queue snapshot' }
    $formType.GetMethod('MoveQueueItem',$instanceFlags).Invoke($form,@(0,4))
    $formType.GetMethod('MoveQueueItem',$instanceFlags).Invoke($form,@(2,0))
    if (($items | ForEach-Object { $_.Game.Id }) -join ',' -ne '2,4,3,1') { throw 'An active game moved or was displaced' }
    $formType.GetField('running',$instanceFlags).SetValue($form,$false)
    'Reordering passed: mouse drag, keyboard, runner order, live pending moves and active-game protection.'
    "All appearance checks passed. Images: $OutputDir"
} finally { $form.Dispose() }
