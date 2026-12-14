---
responsibility:
  owns: verified LordKuper.Common API usage in Equipment Manager
  excludes: product requirements and dependency distribution
  delegates_to: ../../product/requirements.html, ../../../README.md
---

# LordKuper.Common 1.7.0.0

## Canonical source

- Repository: https://github.com/LordKuper/rimworld-common
- Last verified: 2026-12-14 against local source revision `c823f0dc19af3a0c9a9a458f5e13eb624a6df7b0`. `PawnFilterWidget` and `PawnFilter` sources are unchanged from the pinned revision in README, `e972a9f7e52d57b2b9716fb2320239dbfb6017e8`.

## API surface

- `LordKuper.Common.Filters.PawnFilter` exposes `FilterPawnTypes`, `AllowedPawnTypes`, `ForbiddenPawnTypes`, and `TriStateMode`. Its collections belong to each filter instance; `ExposeData` persists its state via Scribe. A filter instance is the target of changes.
- `PawnFilter.Copy()` returns a separate filter with copied collections, suitable for duplicating a loadout without coupling subsequent edits.
- `LordKuper.Common.UI.Widgets.PawnFilterWidget.DoPawnFilter` renders selected `PawnFilterSections`; `PawnTypes` draws the enable control and allowed-type checkboxes, mutating the supplied filter in response to user input. `ForbiddenPawnTypes` suppresses unsupported types in this section.
- `PawnType` defines the selectable categories; the consuming mod remains responsible for its own managed-pawn eligibility and save migration.

## Project conventions

- Reuse the Common widget rather than copying its UI. Existing loadout selections and manual assignment behavior must survive changes to the filter representation.
