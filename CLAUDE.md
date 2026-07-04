# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project: RadialWheel - Windows 11 Desktop Radial Wheel Menu

A lightweight desktop radial wheel menu (轮盘) for Windows 11. Hidden by default, summoned by long-pressing CapsLock (500ms). Users can add app shortcuts and use built-in utilities (audio switcher, always-on-top, color picker, sleep timer, screenshot OCR, boss key).

**Tech Stack**: C# WPF on .NET 8, NativeAOT single-file publish.
**Pattern**: MVVM (manual INotifyPropertyChanged, no framework).

## Build & Run

```bash
# Prerequisites: .NET 8 SDK
dotnet --version  # must be 8.0.x

# Restore
dotnet restore src/RadialWheel/RadialWheel.csproj

# Debug build
dotnet build src/RadialWheel/RadialWheel.csproj -c Debug

# Run (debug)
dotnet run --project src/RadialWheel/RadialWheel.csproj

# Publish (NativeAOT single-file)
dotnet publish src/RadialWheel/RadialWheel.csproj -c Release -r win-x64 --self-contained true -p:PublishAot=true -p:PublishSingleFile=true -o publish/

# If NativeAOT fails with WPF, fall back to single-file without AOT:
dotnet publish src/RadialWheel/RadialWheel.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish/
```

## Architecture

```
shortcuts.json (%APPDATA%/RadialWheel/)
       |
       v (ConfigService.Load)
  WheelConfig → MainViewModel.Items (ObservableCollection<WheelItemViewModel>)
       |
       v (binding)
  RadialWheelControl (Canvas-based ItemsControl)
       |
       v (click)
  WheelItemViewModel.ExecuteCommand → ProcessLaunchService.Launch(path)
```

### Threads
1. **UI Thread**: WPF dispatcher — all UI updates and animations
2. **Hook Thread**: WH_KEYBOARD_LL on a dedicated STA thread — dispatches to UI via `Application.Current.Dispatcher.InvokeAsync`
3. **Icon Thread**: `Task.Run` for icon extraction, results cached in `Dictionary<string, BitmapSource>`

### Key Files
| Layer | File | Purpose |
|-------|------|---------|
| Native | `NativeMethods.cs` | All P/Invoke (user32, kernel32, dwmapi, shell32, gdi32) |
| Service | `GlobalHotkeyService.cs` | WH_KEYBOARD_LL hook, long-press detection |
| Service | `ConfigService.cs` | JSON config read/write |
| Service | `ProcessLaunchService.cs` | Safe Process.Start |
| Service | `IconExtractionService.cs` | SHGetFileInfo icon extraction + cache |
| ViewModel | `MainViewModel.cs` | Items collection, show/hide, wheel positioning |
| View | `MainWindow.xaml` | Transparent overlay, acrylic backdrop, animations |

### Config Format
`%APPDATA%\RadialWheel\shortcuts.json`:
```json
{
  "hotkey": "CapsLock",
  "longPressDurationMs": 500,
  "items": [
    { "name": "VS Code", "executablePath": "C:/.../Code.exe", "iconPath": null, "arguments": "", "enabled": true, "order": 0 }
  ]
}
```

Built-in utilities use `executablePath: "builtin://<action>"` — see `ProcessLaunchService.cs` for the dispatch table.

## Multi-Agent Review Workflow

After each implementation phase, run the review agents in this order:

1. `@.claude/skills/goal-plan-setter/SKILL.md` — plan next phase
2. `@.claude/skills/task-completion-verifier/SKILL.md` — verify current phase completeness
3. `@.claude/skills/code-vulnerability-checker/SKILL.md` — security audit
4. `@.claude/skills/project-manager/SKILL.md` — risk & shortcoming assessment
5. `@.claude/skills/ui-reviewer/SKILL.md` — visual/UX audit (required after Phase 3, optional earlier)

## Coding Conventions
- P/Invoke: single `NativeMethods.cs` partial class, `SetLastError = true` for all imports
- Services: implement `IDisposable` if holding unmanaged resources (hook handles, icon handles)
- No third-party MVVM libraries — manual `INotifyPropertyChanged` + `RelayCommand`
- Nullable reference types enabled (`<Nullable>enable</Nullable>`)
- Hook callback: zero-allocation hot path, never block
- Config paths: always under `%APPDATA%\RadialWheel\`, never hardcode
