# Discord Quest Launcher

A Windows app for queueing Discord game quests, one game at a time.

## Download and run

**[Download DiscordQuestLauncher.exe](https://github.com/jaguan2/discord/raw/refs/heads/main/DiscordQuestLauncher.exe)**

The executable lives at the top of this repository. Download it and double-click
it on Windows 10 or 11. No installer or source files are needed.

To share it with a friend, send **DiscordQuestLauncher.exe** by itself, or share
the download link above. Their settings and cache stay on their own computer.

1. Accept the quests in Discord and keep the Discord desktop app open.
2. Find each game and add it to the queue.
3. Click **Start queue**. The default is 17 minutes per game.

The active game has a countdown and progress bar; the following game is marked
**Next in queue**. Drag rows to reorder, or use Alt+Up/Down. Waiting games can
be reordered during a run. Progress measures local session time, not Discord rewards.
Some games cannot be detected by this launcher. See the
[usage guide and limitations](docs/USAGE.md).

Search tolerates small typos and swapped letters, and ignores spacing and
punctuation. Exact and partial-name matches appear before approximate matches.

## For developers

```text
DiscordQuestLauncher.exe   App to run or share
README.md                 Start here
src/                      Windows app source
scripts/                  Build and command-line tools
tests/                    UI and behavior checks
docs/                     Detailed usage and troubleshooting
artifacts/                Local build leftovers and logs (not committed)
```

Build the root executable using the .NET Framework compiler included with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

Close the launcher before rebuilding. Verify the build with:

```powershell
powershell -NoProfile -STA -ExecutionPolicy Bypass -File .\tests\Verify-Themes.ps1
powershell -NoProfile -STA -ExecutionPolicy Bypass -File .\tests\Verify-Search.ps1
powershell -NoProfile -STA -ExecutionPolicy Bypass -File .\tests\Verify-Scrolling.ps1
```

When publishing source changes, rebuild and include the updated root executable
so the download matches the source. Repository agent instructions remain at the
root in `AGENTS.md` and `CLAUDE.md`.
