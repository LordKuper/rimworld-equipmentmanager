---
responsibility:
  owns: sprint goal, scope and top-level acceptance criteria
  excludes: design decisions, task breakdown, test cases, code
  delegates_to: design documents, plan.md, test-plan.md, audit.md
---

# Sprint 004-equipment-architecture

## Goal

Refactor Equipment Manager (EM) for RimWorld 1.7 into equipment assignment, management, and usage. Make it work standalone and cooperate with the original Simple Sidearms (SS), Rules of Engagement (RoE), and Grab Your Tool! (Continued) (GYT) according to verified capabilities. Keep the existing RimWorld 1.3–1.6 builds and behavior. Preserve current player data and the mod's assignment features while adding native, context-aware physical tool use.

[Research and chosen approach](research.md)

## Acceptance

- AC-1: EM alone determines each pawn's target weapons and tools by role. Preserve automatic and manual loadout selection, existing item rules, ranking, distribution of available instances, and replacement decisions. The assignment layer works independently of the implementations that manage or use those items. Optional mod types and calls stay within their integration boundaries. A new provider can be added without modifying assignment logic.
- AC-2: On RimWorld 1.7, EM builds, loads, and performs assignment and equipment management without SS, RoE, or GYT. Pawns can obtain, carry, replace, and remove assigned primary weapons, sidearms, and work tools while observing game equipment and carrying restrictions. Preserve and restore valid equipment across the applicable standalone flows. Vanilla controls weapon usage. Harmony and LordKuper.Common remain required.
- AC-3: Select equipment management, combat usage, and work usage independently based on detected capabilities, active settings, and verified compatibility. A single executor owns each operation, with explicit handoffs for shared slots. Respect external restrictions and user settings. Prefer external capabilities where safe, use native capabilities for unowned operations, and report conflicts or unavailable capabilities without arbitrarily changing third-party behavior.
- AC-4: With the original SS active, preserve its applicable weapon management, restrictions, memory, restoration, and combat switching. Delegate work switching to SS when it owns that operation. Verify behavior and signatures against the original package used on RimWorld 1.7.
- AC-5: With RoE active and SS absent, deliver EM's assigned weapons to RoE through a verified integration, respect RoE constraints, and retain EM's assigned work tools in the inventory when they are idle. Restore or hand control back to RoE after work and give combat precedence. Respect active CE/RoE ownership settings. Escalate any integration gap requiring a scope reduction before implementing the affected behavior.
- AC-6: When GYT is the work-usage owner, EM supplies assigned tools and GYT uses them under its own rules. GYT works with EM without SS or RoE. Verify noncompeting behavior and restoration in the SS/GYT and RoE/GYT configurations, including the actual settings required for coexistence.
- AC-7: The native work engine evaluates the activity at job and toil granularity and uses the available work type, work giver, skill, recipe, target, and relevant gameplay stats. Validate discovered effect groups including speed, yield, quality, success and failure risk, medicine, social activity, research, construction and repair, mining, plants, food preparation, crafting, animal work, and pawn capabilities. Provide a way to define additional activities and third-party effects and surface unsupported contexts without guessing.
- AC-8: Native tool selection considers the equipped item and carried candidates, including weapons and other eligible gear with work effects. Respect equip restrictions and EM rules and weights. Evaluate positive and negative additive and multiplicative effects, combined outcomes, pawn-specific baseline and limits. Retain the current item when benefit is absent or switching is immaterial. Verify coherent assignment and usage scoring with no needless repetitive switches.
- AC-9: Native tool usage physically equips the selected item while its stats affect the work, using vanilla equipment or the agreed management operation. Test changes within and between jobs, interruptions, forced jobs, manual equip changes, drafted and undrafted combat, hunting, self-defense, fleeing, incapacitation, mental breaks, tool loss, changes to assignment or carry limits, map transfers, caravans, save/load, and pawn death or removal. Restore or hand back safely, prioritize combat and player actions, and verify no item loss, duplication, switching loops, or interruption of higher-priority actions.
- AC-10: Preserve existing loadouts, rules, settings, pawn assignments, import/export, and supported saves, migrating changed data automatically if necessary. Preserve recorded behavior with Combat Extended and other supported integrations. Keep the shipped 1.3–1.6 binaries and gameplay unchanged and verify that dependency changes apply only to 1.7.
- AC-11: Avoid full gear/stat scans per tick and unnecessary jobs or switches. Verify update costs against the pre-change release in comparable large-colony workloads that exercise many pawns, tools, and active mods. Set the measurement method and acceptable regression threshold before implementation. Provide bounded diagnostics for detected mods, owners, decision reasons, integration failures, and degraded functionality.
- AC-12: Verify isolated behavior with automated tests and in-game scenarios on RimWorld 1.7 for EM, EM+SS, EM+RoE, EM+GYT, EM+SS+GYT, and EM+RoE+GYT, with regression cases for existing integrations. Record versions, relevant settings, and evidence for each claimed configuration. Update the architecture documentation, ADRs, user documentation, and Steam Workshop dependency and compatibility descriptions for the validated release.

## Out of scope

- A new combat AI or replacement for SS or RoE combat systems.
- Making SS and RoE compatible with each other.
- Porting this architecture to RimWorld 1.3–1.6.
