# Notes

Working documents for the maintainer and for AI sessions: what waits on a decision, what is planned, and what is done. Nothing here is user documentation; what a user needs belongs in the root `README.md`.

Links run one way, from here outwards: source code and the README do not cite a page in this folder.

## What is where

| Path | Holds | Lifetime |
|---|---|---|
| [`now.md`](now.md) | **Open this first.** What waits on the maintainer, the roadmap by milestone, and what is done | Ongoing |
| [`plans/`](plans) | One document per piece of planned work, settled before building | Reduced to what is open when the work lands |
| [`plans/foundation.md`](plans/foundation.md) | The concept, the domain model and the numbered decisions | Until the first milestones are built |
| [`plans/welcome-and-demo.md`](plans/welcome-and-demo.md) | The welcome page and the read-only demo, landed: what stayed open, what was not checked and the settled questions | Until its open points are closed or moved |
| [`plans/seasons.md`](plans/seasons.md) | The park on the welcome page and in the shell, and the choice of season and motion | Until the maintainer has reviewed the work |
| [`plans/m3-rework.md`](plans/m3-rework.md) | M3, under way: cards that stay where they are put and refactoring round 3, with the six agreed directions, what the review found, the decisions, the ten steps, of which the first is built, and the conversion of the database | Until its steps are built |
| [`plans/m3-rework-feedback.md`](plans/m3-rework-feedback.md) | The feedback on the M3 plan, folded into it on 2026-12-25 | Until the maintainer deletes it |
| [`plans/m3-rework-feedback-v2.md`](plans/m3-rework-feedback-v2.md) | Second review of the merged plan, including the mapping check and proposed tests for concurrent edits and database upgrades; folded into the plan on 2026-12-25 | Until the maintainer deletes it |
| [`plans/m1-items.md`](plans/m1-items.md) | M1, landed: what stayed open, what was not checked, the refactors and the settled questions | Until its open points are closed or moved |

## How to use them

- Start a session from `now.md`; follow its link to the plan that owns the work.
- A new piece of work gets a plan in `plans/` first: the goal, the decisions, the open questions, the steps.
- When work lands, update `now.md` and the plan in the same change, with the validation actually performed.
- A row added to this table when a page is added keeps the folder readable.