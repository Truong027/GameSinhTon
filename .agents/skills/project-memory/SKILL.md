---
name: project-memory
description: >-
  Persistent compressed memory for EmberIsle. Read references/memory-snapshot.md and
  references/sprint-tracker.md at the start of a session instead of re-reading design docs
  or scanning the repository. Update sprint-tracker.md after finishing a slice or architectural
  decision so future turns and sessions consume minimal quota.
---

# Project Memory Protocol — EmberIsle

> Goal: Give any AI coding session 95% of project context in **< 3 KB** of reads instead of scanning `EmberIsle_Unity/`.

## Mandatory Session Workflow

### 1. Start of Session (Max 2 Short Reads)
1. Read [references/sprint-tracker.md](./references/sprint-tracker.md) to see the current stage, active files, and latest verified test counts.
2. Read [references/memory-snapshot.md](./references/memory-snapshot.md) for locked invariants, `.asmdef` boundaries, and the doc lookup map (`GEMINI.md`, `PROJECT_BLUEPRINT.md`, `design.md`).
3. **DO NOT** read unrelated scripts or scan `EmberIsle_Unity/` "just to be thorough".

### 2. During Implementation (On-Demand Lookup Only)
- Open `GEMINI.md`, `PROJECT_BLUEPRINT.md`, or `design.md` only when checking a rule/stat you do not already have, using `Select-String` / `rg -n` first for targeted slices (`<= 120` lines).
- Do not re-read `memory-snapshot.md` in the same session unless compacted.

### 3. End of Milestone / Sprint Slice (Write Back Memory)
Update [references/sprint-tracker.md](./references/sprint-tracker.md) **only when meaningful state changes** (bullet-only, `< 80` lines total):
- Move completed items to `Done` with verified EditMode/PlayMode results.
- Record any new architectural decision, SO asset, or bug fix invariant so the next agent does not repeat the investigation.
- Keep `sprint-tracker.md` compact; prune obsolete notes instead of appending logs forever.
