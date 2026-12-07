param([string]$Executable = "$PSScriptRoot\..\DiscordQuestLauncher.exe")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path $Executable))
$formType = $assembly.GetType('DiscordQuestLauncher.MainForm')
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$form = [Activator]::CreateInstance($formType, [object[]]@(,[string[]]@()))
function Field($name) { ,$formType.GetField($name,$flags).GetValue($form) }
function Search($query) {
    (Field 'searchBox').Text = $query
    @((Field 'gameList').Items | ForEach-Object { $_.Name })
}
function FirstMatch($query, $expected) {
    $results = @(Search $query)
    if ($results.Count -eq 0 -or $results[0] -ne $expected) { throw "Search '$query': expected '$expected' first, got $($results -join ', ')" }
}
try {
    $json = '[{"id":"1","name":"Where Winds Meet"},{"id":"2","name":"Fortnite"},{"id":"3","name":"ARKNIGHTS: ENDFIELD"},{"id":"4","name":"NTE"},{"id":"5","name":"Fortnight Adventures"},{"id":"6","name":"Fortnite Festival"},{"id":"7","name":"The Fortnite Companion"},{"id":"8","name":"War Thunder"}]'
    $games = $formType.GetMethod('ParseGames',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@($json))
    (Field 'allGames').AddRange($games)
    FirstMatch 'wher winds meet' 'Where Winds Meet'
    FirstMatch 'where widns meet' 'Where Winds Meet'
    FirstMatch 'where windz meeet' 'Where Winds Meet'
    FirstMatch 'fortnitte' 'Fortnite'
    FirstMatch 'forntite' 'Fortnite'
    FirstMatch 'arknigts endfeld' 'ARKNIGHTS: ENDFIELD'
    FirstMatch 'endfeild' 'ARKNIGHTS: ENDFIELD'
    FirstMatch 'ARKNIGHTS ENDFIELD' 'ARKNIGHTS: ENDFIELD'
    FirstMatch '  wherewindsmeet  ' 'Where Winds Meet'
    FirstMatch 'nte' 'NTE'
    $ranked = @(Search 'fortnite')
    if (($ranked | Select-Object -First 3) -join '|' -ne 'Fortnite|Fortnite Festival|The Fortnite Companion') { throw 'Exact and substring matches must precede fuzzy matches' }
    if (@(Search 'zzqxxvv').Count -ne 0) { throw 'Unrelated query should return no matches' }
    if (@(Search 'ntr').Count -ne 0) { throw 'Three-letter searches must not fuzzy-match unrelated acronyms' }
    if (@(Search '   ').Count -ne 8) { throw 'Empty search must restore catalog' }
    (Field 'viewBox').SelectedItem = 'Common'
    FirstMatch 'wher winds meet' 'Where Winds Meet'
    if (@(Search 'fortnitte').Count -ne 0) { throw 'Fuzzy search escaped the Common filter' }
    (Field 'history').Clear()
    [void](Field 'history').Add('2')
    (Field 'viewBox').SelectedItem = 'Previously run'
    FirstMatch 'forntite' 'Fortnite'
    if (@(Search 'wher winds meet').Count -ne 0) { throw 'Fuzzy search escaped the history filter' }
    'Search passed: deletions, insertions, substitutions, swapped letters, two typos, partial words, punctuation, ranking and view filters.'

    $catalog = Join-Path $env:LOCALAPPDATA 'DiscordQuestLauncherUI\detectable.json'
    if (Test-Path $catalog) {
        $games = $formType.GetMethod('ParseGames',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@([IO.File]::ReadAllText($catalog)))
        (Field 'allGames').Clear()
        (Field 'allGames').AddRange($games)
        (Field 'viewBox').SelectedItem = 'All games'
        $watch = [Diagnostics.Stopwatch]::StartNew()
        FirstMatch 'where widns meet' 'Where Winds Meet'
        $watch.Stop()
        "Live catalog: $($games.Count) titles, typo search completed in $($watch.ElapsedMilliseconds) ms."
    }
} finally { $form.Dispose() }
