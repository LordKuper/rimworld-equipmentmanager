# Test plan — entry 3

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| Home-map slave eligibility in Assign, AC-2 and AC-4 | A stored slave Auto assignment could remain visible after the pawn leaves the eligible roster. Applying the guard to manual assignments could hide a player's explicit choice. | Existing component regression for an unspawned colony slave and a manual assignment control, plus full NUnit suite | keep | The review-fix test already demonstrates failure against the prior display logic. No new test is needed in this entry. |
| XML weapon-removal regression evidence and test style, AC-3 and AC-5 | An imported Slave loadout can change equipment behavior if a missing field is interpreted as true. | Existing import regression with omitted and explicit XML values, plus formatting check | keep | The review fix extended the existing import test and proved the default-value mutation. The parser behavior remains covered without duplicating tests. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
