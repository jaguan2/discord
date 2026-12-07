param([string]$Executable = "$PSScriptRoot\..\DiscordQuestLauncher.exe")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -TypeDefinition 'using System; using System.Runtime.InteropServices; public static class ScrollNative { [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l); }'
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path $Executable))
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$list = [Activator]::CreateInstance($assembly.GetType('DiscordQuestLauncher.WarmListBox'))
$list.Size = New-Object Drawing.Size(460,500)
$hostType = $assembly.GetType('DiscordQuestLauncher.SmoothScrollHost')
$scrollHost = [Activator]::CreateInstance($hostType,[object[]]@($list))
$form = New-Object Windows.Forms.Form
$form.ShowInTaskbar = $false
$form.StartPosition = 'Manual'
$form.Location = New-Object Drawing.Point(-30000,-30000)
$form.Size = New-Object Drawing.Size(500,560)
$form.Controls.Add($scrollHost)
try {
    $form.Show()
    [Windows.Forms.Application]::DoEvents()
    # The catalog arrives after the window opens, in a batched update.
    $list.BeginUpdate()
    1..1000 | ForEach-Object { [void]$list.Items.Add("Game $_") }
    $list.EndUpdate()
    $list.Update()
    [Windows.Forms.Application]::DoEvents()
    $before = $hostType.GetField('thumb',$flags).GetValue($scrollHost)
    if ($before.IsEmpty) { throw 'Scrollbar did not appear after catalog population' }
    $script:largestInvalidatedWidth = 0
    $scrollHost.add_Invalidated({ param($sender,$e) $script:largestInvalidatedWidth = [Math]::Max($script:largestInvalidatedWidth,$e.InvalidRect.Width) })
    $watch = [Diagnostics.Stopwatch]::StartNew()
    # Page down through the native list, just as its scrollbar does.
    [void][ScrollNative]::SendMessage($list.Handle,0x0115,[IntPtr]3,[IntPtr]::Zero)
    $after = $hostType.GetField('thumb',$flags).GetValue($scrollHost)
    $watch.Stop()
    if ($list.TopIndex -le 0) { throw 'Native page-down did not move the game list' }
    if ($after.Y -le $before.Y) { throw 'Scrollbar thumb lags behind the list until the polling timer runs' }
    if ($script:largestInvalidatedWidth -gt 18) { throw "Scrolling repainted the whole pane ($script:largestInvalidatedWidth px) instead of just the scrollbar" }
    $watch.Restart()
    1..80 | ForEach-Object {
        [void][ScrollNative]::SendMessage($list.Handle,0x0115,[IntPtr]1,[IntPtr]::Zero)
        $list.Update()
        $scrollHost.Update()
    }
    $watch.Stop()
    "80 native scroll steps: $($watch.ElapsedMilliseconds) ms; scrollbar repaint width: $script:largestInvalidatedWidth px."
    # Mouse wheel must still move the list, independent of the thumb.
    $top = $list.TopIndex
    [void][ScrollNative]::SendMessage($list.Handle,0x020A,[IntPtr](-120 * 65536),[IntPtr]::Zero)
    if ($list.TopIndex -le $top) { throw 'Mouse wheel stopped moving the list' }
    # Dragging through the host must preserve native position and keyboard state.
    $hostType.GetMethod('ScrollTo',$flags).Invoke($scrollHost,@(200))
    if ($list.TopIndex -ne 200) { throw 'Thumb scrolling did not reach requested row' }
    $list.SelectedIndex = 205
    if ($list.SelectedItem -ne 'Game 206') { throw 'Native list selection changed' }
    'Scrolling passed: immediate thumb updates, narrow repaints, native wheel and drag positioning.'
} finally { $form.Dispose() }
