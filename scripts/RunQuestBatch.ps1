[CmdletBinding()]
param(
    [int]$Minutes = 17,
    [ValidateSet('Aniimo','Delta Force','War Thunder','Dragonheir: Silent Gods')]
    [string]$StartAt = 'Aniimo'
)
$ErrorActionPreference = 'Stop'
$runtime = [IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'DiscordQuestLauncher'))
$expectedRuntime = [IO.Path]::GetFullPath((Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'DiscordQuestLauncher'))
if ($runtime -ne $expectedRuntime) { throw 'Unexpected runtime directory' }
$logDir = Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts\quest-logs'
New-Item -ItemType Directory -Path $logDir -Force | Out-Null
$statusPath = Join-Path $logDir 'batch-status.txt'
function Status([string]$message) { ('[{0:yyyy-MM-dd HH:mm:ss}] {1}' -f (Get-Date),$message) | Add-Content -LiteralPath $statusPath }
$mutex = New-Object Threading.Mutex($false,'Local\DiscordQuestLauncherBatch')
if (-not $mutex.WaitOne(0)) { throw 'A quest batch is already running' }
$batch = @(
    @{ Game = 'Aniimo'; Process = 'aniimo'; Relative = 'aniimo.exe' },
    @{ Game = 'Delta Force'; Process = 'deltaforceclient-win64-shipping'; Relative = 'win64\deltaforceclient-win64-shipping.exe' },
    @{ Game = 'War Thunder'; Process = 'aces'; Relative = 'aces.exe' },
    @{ Game = 'Dragonheir: Silent Gods'; Process = 'dragonheir'; Relative = 'dragonheir silent gods\dragonheir.exe' }
)
$startIndex = [Array]::IndexOf([string[]]$batch.Game, $StartAt)
$batch = @($batch | Select-Object -Skip $startIndex)
try {
    if (Get-Process LeagueClientUx -ErrorAction SilentlyContinue) {
        Status 'Waiting for League of Legends and its client to close before starting quests.'
        while (Get-Process LeagueClientUx -ErrorAction SilentlyContinue) { Start-Sleep -Seconds 5 }
        Start-Sleep -Seconds 5
    }
    Status ('Batch started. ' + $batch.Count + ' games run sequentially, starting with ' + $StartAt + '.')
    foreach ($item in $batch) {
        for ($attempt = 1; $attempt -le 2; $attempt++) {
            if (-not (Get-Process -Name Discord -ErrorAction SilentlyContinue)) { throw 'Discord is not running. Batch stopped.' }
            $existing = @(Get-Process -Name $batch.Process -ErrorAction SilentlyContinue)
            if ($existing.Count) { throw 'A requested game is already running. Batch stopped to avoid overlapping activities.' }
            $out = Join-Path $logDir ($item.Process + '-' + $attempt + '.log')
            $err = Join-Path $logDir ($item.Process + '-' + $attempt + '.error.log')
            $arguments = '-NoProfile -ExecutionPolicy Bypass -File "{0}" "{1}" -Minutes {2}' -f (Join-Path $PSScriptRoot 'QuestLauncher.ps1'),$item.Game,$Minutes
            Status ('Starting ' + $item.Game + ', attempt ' + $attempt)
            $runner = Start-Process powershell.exe -ArgumentList $arguments -WindowStyle Hidden -PassThru -RedirectStandardOutput $out -RedirectStandardError $err
            # Retain the native process handle so Windows PowerShell can read
            # the exit code even after the child process has disappeared.
            $runnerHandle = $runner.Handle
            Start-Sleep -Seconds 10
            $expectedExe = Join-Path (Join-Path $runtime 'games') $item.Relative
            $gameProcess = @(Get-Process -Name $item.Process -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $expectedExe })
            if ($gameProcess.Count -ne 1 -or $gameProcess[0].MainWindowHandle -eq 0) {
                if (-not $runner.HasExited) { Stop-Process -Id $runner.Id -Force }
                $gameProcess | Stop-Process -Force
                throw ('No valid process window for ' + $item.Game + '. Batch stopped.')
            }
            Status ('Verified ' + $item.Game + ' window: ' + $gameProcess[0].MainWindowHandle)
            while (-not $runner.WaitForExit(5000)) {
                if (Get-Process LeagueClientUx -ErrorAction SilentlyContinue) {
                    Stop-Process -Id $runner.Id -Force -ErrorAction SilentlyContinue
                    $gameProcess | Stop-Process -Force -ErrorAction SilentlyContinue
                    throw 'League reopened during the quest. Batch stopped to avoid counting unreliable timers.'
                }
            }
            $exitCode = $runner.ExitCode
            $runner.Dispose()
            if ($exitCode -eq 0) { Status ('Finished ' + $item.Game); break }
            if ($exitCode -eq 3 -and $attempt -lt 2) { Status ('Process died early; retrying ' + $item.Game); continue }
            throw ($item.Game + ' failed with exit code ' + $exitCode)
        }
    }
    if ($runtime -eq $expectedRuntime -and (Test-Path -LiteralPath $runtime)) {
        Remove-Item -LiteralPath $runtime -Recurse -Force
    }
    Status 'Batch finished; temporary launcher files cleaned up. Check Discord to claim rewards.'
} catch {
    Status ('ERROR: ' + $_.Exception.Message)
    throw
} finally {
    $mutex.ReleaseMutex()
    $mutex.Dispose()
}
