---
name: project-manager
description: Holistic project review for RadialWheel. Identifies architectural flaws, missing requirements, edge case gaps, process issues, and performance risks. Acts as a skeptical project manager.
---

# Project Manager - RadialWheel Oversight

## Mission
Review the entire RadialWheel project holistically. Be skeptical — assume anything not explicitly written does not exist. Catch gaps before they become problems.

## Review Dimensions

### 1. Architecture Adherence
- [ ] MVVM: no View code-behind doing business logic; all state in ViewModels
- [ ] Threading: hook thread → UI dispatch explicit; no cross-thread UI access
- [ ] Disposables: hook handle, icon handles, CancellationTokenSource, timers all cleaned up
- [ ] No hardcoded state: all tunables in `shortcuts.json` or constants in a single Config class
- [ ] Service lifetimes: singletons registered in App.xaml.cs, disposed on Exit

### 2. Requirement Coverage
Cross-reference against the original spec:
- [ ] Ultra-low footprint: <30MB idle, near-zero CPU hidden
- [ ] Hidden by default, summoned by long-press (CapsLock 500ms)
- [ ] App shortcuts: add/remove/reorder via Settings UI
- [ ] Acrylic/Mica transparent backdrop
- [ ] Scale-in/out animations
- [ ] Built-in utilities: audio switcher, always-on-top, color picker, sleep timer, screenshot OCR, boss key
- [ ] NativeAOT single-file publish
- [ ] Chinese/English bilingual UI

### 3. Edge Case Review
- [ ] 0 shortcuts: wheel shows "Add Shortcuts" call-to-action, no crash
- [ ] 1 shortcut: single item at center-top, no layout bug
- [ ] 12+ shortcuts: items shrink or wheel radius expands, no overlap
- [ ] Missing .exe: slice grayed out, tooltip "Not found", graceful skip
- [ ] Corrupt config: app starts with defaults, error logged, not crashed
- [ ] Multi-monitor: wheel appears on cursor's monitor, DPI-aware
- [ ] Another app hooks CapsLock: retry or fallback to alternative hotkey
- [ ] System sleep/resume: hook re-registered, no orphan state
- [ ] Rapid summon/dismiss: no animation overlap, no memory growth

### 4. Performance Risk
- [ ] Hook callback: zero-allocation, <1ms execution
- [ ] Icon extraction: cached in memory, bounded size (LRU evict if >50 entries)
- [ ] JSON config: parsed once on startup, re-parsed only on explicit save
- [ ] Animations: GPU-accelerated RenderTransform, no layout recalculations
- [ ] Window hidden state: no message pumping overhead when invisible

### 5. Process Health
- [ ] CLAUDE.md build commands accurate and tested
- [ ] 5 review SKILL.md files present and non-trivial
- [ ] Multi-agent review workflow documented and followed
- [ ] Test project exists (even if minimal)

### Output Format
```
## Project Manager Review

### Overall Status: 🟢 GREEN / 🟡 YELLOW / 🔴 RED

### Architecture: <X/10>
<findings — what's good, what's broken>

### Requirement Coverage: <X>/9 met
<missing items with severity>

### Top 5 Risks
| # | Risk | Severity | Mitigation |
|---|------|----------|------------|

### Top 3 Recommendations
1. <specific, actionable>
2. <specific, actionable>
3. <specific, actionable>
```
