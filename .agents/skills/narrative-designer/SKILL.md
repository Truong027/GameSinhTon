---
name: narrative-designer
description: Project-local narrative design & branching Ink (.ink) dialogue skill for EmberIsle. Enforces 3-Act structure, island lore consistency, character/journal voices, UI line budgets, and zero-dead-end verification via InkStoryRunner.
---

# Narrative Designer Skill — EmberIsle (`inkle/ink`)

Use this skill when writing, expanding, or auditing `EmberIsle_Unity/Assets/_Project/Narrative/emberisle_story.ink`.

## 1. Files in This Skill
1. **[world-bible.md](world-bible.md)** — Canonical EmberIsle geography (6 regions), Shadow Stalkers & Blood Moon rules, Ancient Conduit lore, and the 3 endings.
2. **[character-voices.md](character-voices.md)** — Tone and `#speaker:` formatting for castaway journals, coastal radio logs, basalt tablets, and the Ancient Conduit.

## 2. Hard Narrative & Technical Rules
- **3-Act & 3-Ending Structure**:
  - **Act I**: Castaway survival & campfire/nutrition guidance (`castaway_journal_1`).
  - **Act II**: Island clues, Coastal Relay 09, Shipwreck Reef salvage, and Ashen Caldera braziers (`coastal_radio_log`, `shipwreck_captains_log`, `caldera_tablet_lore`).
  - **Act III**: Monolith resolution (`ancient_conduit_gate`) leading to all 3 endings:
    - `ending_flare_rescue` (needs/uses `RadioBattery` signal)
    - `ending_conduit_awakening` (uses `AncientShard` attunement)
    - `ending_island_sovereign` (rejects rescue and claims EmberIsle)
- **Ink Tags Supported by `InkStoryRunner` / `NarrativeManager`**:
  - `#speaker: <Display Title>`
  - `#grant_item: <ItemId>:<Count>` (valid `ItemDataSO` IDs from `design.md`)
  - `#ending: <ending_id>`
- **Zero Dead-End Invariant**: Every knot (`=== knot_name ===`) must cleanly terminate (`-> END` or `-> DONE`) or divert to a valid knot; verify with `InkStoryRunner.ValidateNoDeadEnds()` in EditMode tests.
- **UI Line Budgets**: Keep dialogue beats concise (`<= 220` chars per beat) and choice labels short (`<= 52` chars) so `NarrativeDialoguePanel` never overflows.
