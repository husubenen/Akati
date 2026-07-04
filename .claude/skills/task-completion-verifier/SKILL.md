---
name: task-completion-verifier
description: Cross-references the implementation plan against actual deliverables. Checks file existence, verifies dotnet build succeeds, confirms all phase tasks are complete.
---

# Task Completion Verifier - RadialWheel

## Mission
Given a phase checklist from the implementation plan, verify every item is objectively complete. Do NOT trust claims — verify by reading files and running commands.

## Verification Process

### Step 1: Read the Phase Specification
From the implementation plan or CLAUDE.md, extract the exact list of expected deliverables for the current phase.

### Step 2: File Existence Check
For each file listed in the project structure, verify it exists at the specified path. Flag any missing files.

### Step 3: Build Verification
```bash
dotnet build src/RadialWheel/RadialWheel.csproj -c Debug
```
- Confirm 0 errors
- List all warnings with file locations
- If NativeAOT publish is expected this phase:
  ```bash
  dotnet publish src/RadialWheel/RadialWheel.csproj -c Release -r win-x64 --sc -p:PublishAot=true -p:PublishSingleFile=true -o publish/
  ```
  - Confirm output .exe exists and is not 0 bytes

### Step 4: Feature Completeness per Phase

**Phase 1 (Skeleton)**:
- [ ] RadialWheel.sln references RadialWheel.csproj
- [ ] All stub files exist in Models/, Services/, ViewModels/, Views/
- [ ] NativeMethods.cs has DllImport declarations for all required APIs
- [ ] .csproj has PublishAot, PublishSingleFile, UseWPF, UseWindowsForms
- [ ] app.manifest exists with PerMonitorV2 DPI awareness

**Phase 2 (Core)**:
- [ ] MainWindow: transparent, maximized, no window chrome, system tray icon
- [ ] GlobalHotkeyService: WH_KEYBOARD_LL hook on STA thread, long-press timer
- [ ] ConfigService: Load/Save JSON, graceful corrupt handling
- [ ] ProcessLaunchService: Process.Start with error handling, builtin:// dispatch
- [ ] RadialWheelControl: Canvas layout, N slices at correct angles
- [ ] SettingsWindow: ListView, Add/Remove/Reorder, Save/Cancel
- [ ] End-to-end: long-press → wheel appears → click item → app launches → wheel hides

**Phase 3 (Polish)**:
- [ ] Acrylic/Mica backdrop applied via DwmSetWindowAttribute(38)
- [ ] Scale animation (0→1, 300ms, EaseOutBack) on summon
- [ ] Scale animation (1→0, 200ms, EaseInCubic) on dismiss
- [ ] Icon extraction via SHGetFileInfo with caching
- [ ] Idle memory <30MB, CPU ≈0% when hidden
- [ ] Deep theme colors, rounded corners, Segoe UI font

### Step 5: CLAUDE.md Accuracy
Run each build command in CLAUDE.md — they must work as documented.

## Output Format
```
## Task Completion Report — Phase <N>

| # | Task | Status | Evidence |
|---|------|--------|----------|
| 1 | <task> | ✅/❌ | <file path or error> |

Summary: X/Y tasks complete (<percentage>%)
Blockers: <list of blocking issues or "None">
```
