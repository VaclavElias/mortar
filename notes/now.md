# Now

The one page to open first: what waits on you, the roadmap, and what is done. What is decided and cannot be read from the code is in [decisions.md](decisions.md). Updated 2027-01-01.

Mortar runs on an Azure web app. You can sign in with Google or Microsoft, add items, open one to write its notes, mark them done, star, archive and delete them, several at once, sort them into projects, label them, search them, arrange the project cards as you like and share a project; a visitor can look round a read-only demo.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- ⏸ **Azure DevOps sprints in a project, a trial, wait on your look**, version 0.3.5.0, with no script. Step 1 of [plans/subtasks-and-azure-devops.md](plans/subtasks-and-azure-devops.md).
    - **What it does**: a project you link shows the sprints you name under its own items, on its page and on its card, read-only and kept in memory until the app restarts. A story shows its state when somebody works on it, and how many of its tasks are closed; the arrow before the title, or that count, opens its tasks, and the arrow in the sprint's heading opens them all. A title opens the work item in Azure DevOps. The round arrow reads the sprints, and again. Within a sprint the open stories stand first and the closed ones below, and a linked project with no items of its own shows no "Nothing here" above its sprints.
    - **What you set, in user secrets or the Key Vault and nowhere else**: `AzureDevOps:Organisation`, `AzureDevOps:Project`, `AzureDevOps:Token` (a personal access token that may read work items), `AzureDevOps:Sprints:0`, `AzureDevOps:Sprints:1` and so on (the sprints' names), `AzureDevOps:MortarProjectId` (the number in the project's address) and `AzureDevOps:UserId` (your row in `Users`, which the account page shows as "User number"). With one of them missing nothing shows. Only that user, on that project, which must be the user's own, gets the sprints.
    - **Validated**: the build has no warnings, 515 tests pass, NDepend reports ND1407 alone. In a browser, on a build of my own with a throwaway database, which is dropped again, against a made-up Azure DevOps of my own: the page and the card, stories opened one by one and all at once, light and dark on the page, a phone's width with no sideways scroll, and a reading that fails, which says why and keeps the sprints from before.
    - **Seen by you with a real sprint (2027-01-01)**, and by me in your running app: the card with every story opened, in dark mode. **Not checked**: the two changes after that look (open stories first, no empty state) in a browser. A project of the Scrum process comes in the order of ids, not of the backlog. Not checked either: Firefox, the densities.

## 1. Roadmap

What is in hand first, then what is next, in the order I think it should go.

- 🟡 **Now: using the app and refining it** - you test Mortar and ask for what makes it friendlier to use, a piece at a time; M4 and M5 wait for that (your word, 2026-12-26).
- ⬜ **M4, GitHub Issues** - a project is linked by its owner and needs nothing of sharing. What is agreed for it → [decisions.md](decisions.md#for-m4-and-m5-external-sources). It starts with a plan.
    - ⬜ Connect a GitHub account; link a project to a repository.
    - ⬜ Import, then push local changes, then webhooks in place of polling.
- ⬜ **M5, Azure DevOps** - the same shape as M4 behind the same abstraction.
- 🟡 **Subtasks, and Azure DevOps as a trial** - ahead of M4, by your word of 2027-01-01 → [plans/subtasks-and-azure-devops.md](plans/subtasks-and-azure-devops.md).
    - 🟡 Step 1: sprints of Azure DevOps in a linked project, read-only and in memory. Built, waits on your look (Section 0).
    - ⬜ Step 2: Mortar's own subtasks, an item with a parent, one level deep; it needs a script.
- 💡 **M7, later** - what has no date yet, in no order:
    - Saved searches, decided in detail → [decisions.md](decisions.md#for-m7-later).
    - Live pages for others: telling somebody else who sees a shared project of a change, and a second instance of the app → [decisions.md](decisions.md#for-m7-later).
    - Snooze and due dates with a reminder.
    - A third sign-in provider (GitHub), and linking a second login to a signed-in user, so one person with Google and Microsoft is one user.
    - A second database provider (PostgreSQL), for a cheap self-hosted setup.
    - Full-text search in place of the simple one.
    - Personal labels that follow an item across projects, if the inbox's own labels are not enough.

## 2. Done

Newest first, a line each. What a piece of work did is in its commit. Work that waits on your review is in Section 0, with what was checked; once it is committed it is a line here.

- 2026-12-29 - The item's dialog has Bootstrap's header, and a narrow screen shows a whole title (0.3.4.0).
- 2026-12-26 - In the item's dialog the tick, the star and the close button stand at the first line of a long title (0.3.1.3).
- 2026-12-26 - An add box keeps what is typed straight after Enter, and the title in the item's dialog shows in full until it is clicked (0.3.1.2).
- 2026-12-26 - The schema as one script, `sql\001-initial.sql`, in place of eleven (0.3.1.1). You ran the statement that left the hosted database's `SchemaVersions` with its first row.
- 2026-12-26 - Ctrl+Click on an item's title copies the item with its notes (0.3.1.0).
- 2026-12-26 - M3, cards that stay where you put them and refactoring round 3 (0.2.3.0 to 0.3.0.1).
- 2026-12-25 - M2, everyday use: search with its filters, "New item", the hint of notes, the sidebar's counts, the keys of a list (0.2.0.0 to 0.2.2.2).
- 2026-12-18 - Bootstrap compiled from its Sass, thirteen colours and the theme page; the About and the account page; the density of rows; export and import; the seasons (0.1.14.0 to 0.1.19.3).
- 2026-12-09 - M6, sharing, brought forward by you; sign-in with a personal Microsoft account (0.1.8.0 to 0.1.13.0).
- 2026-12-07 - The welcome page and the demo; the deployment to Azure by a workflow run by hand.
- 2026-12-06 - M1, items for one user.
- 2026-12-04 - M0, the ground: the shell on Bootstrap 6 and the conventions.