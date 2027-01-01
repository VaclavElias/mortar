# Subtasks, and Azure DevOps as a trial

Talked through with the maintainer on 2027-01-01. Nothing here is built. It brings a part of M5 forward as a trial, ahead of M4, so that the maintainer can judge the look with real work items before a table is made for them. What is agreed for M4 and M5 in [decisions.md](../decisions.md#for-m4-and-m5-external-sources) stands; the trial is a shortcut beside it and not a second design.

## Decided

- **A subtask is an item with a parent**, one level deep. It is not a bullet of the notes: a bullet has no id, no state and no address, so it could not be matched at the next load or ticked there later, and Mortar's notes stay apart from what comes from outside.
- **A subtask has a title and done**, and nothing else is offered for it: no notes, no labels, no star, no projects of its own, no subtasks. It is where its parent is and is seen and changed by whoever sees and changes the parent.
- **A parent can be done while a subtask is open**, as in Azure DevOps. The parent shows a count, "0/2".
- **A subtask can be moved to another parent** by dragging, and by a menu, since a drag does not work on a touch screen.
- **Azure DevOps first, read-only, in memory**, until the app restarts. The whole sprint is loaded, not one person's work; choosing by person may come later.
- **A project is linked to a source.** The maintainer makes a project, or takes one that has items already, and links it to one or several sprints, by their names. Local items and those from outside stand in one project.
- **A personal access token** is enough for the trial. The connection flow of the decisions, with its stored and encrypted token, comes with the real M5.
- **Ticks are for Mortar's own items** for now. What comes from Azure DevOps or GitHub shows its state and is not ticked here.

## Step 1: the trial, with no script - built in 0.3.5.0, waits on the maintainer's look

How it works is said beside the code: `ExternalSprintQueries`, `AzureDevOpsClient`, `ExternalSprintList`. The settings to give it are in `now.md`. What follows is what was planned; where the build differs it says so at the end of this step.

What is loaded lives in memory and is shown in the linked project. Nothing is written to the database.

- **Settings, in user secrets or the Key Vault alone**: the organisation, the project, the team, the sprints, the token, the id of the Mortar project that is linked, and the id of the user it is loaded for. None of it goes in `appsettings.json`, the notes, a test or a commit: the repository is public and the names are a company's.
- **For one user alone.** Mortar is hosted and has a demo: what is loaded is kept under the user it was loaded for, and a query for anybody else answers with nothing. A test says so, beside `SharingTests`.
- **Behind an interface in `Mortar.Core`**, say `IExternalSource`, that answers with read models: a work item with its id there, its title, its state, who it is assigned to, its address, and its children. The Azure DevOps client is in `Mortar.Infrastructure`, as the structure says a client for an external system is. GitHub becomes the second implementation.
- **Loading**: one query for the user stories of the chosen sprints with their child tasks, in the backlog's order. A button on the project's page loads again; no job yet.
- **Showing**: the linked project's page and its card show the work items as a section of their own under the local items, headed by the sprint's name, in Azure DevOps's order and not newest first. A title opens the work item in Azure DevOps in a new tab. A state that is neither new nor closed, Active, is a small badge; closed ones are struck through as done items are.
- **Why a section of its own**: an item in memory has no id of Mortar's, so it cannot be opened in the dialog, starred, labelled, selected or put in a second project. Mixing it among the rows would offer controls that do nothing.
- **The subtasks' look is built here**, on the work items, so it can be judged first: see below.
- **As built, and different from the plan**: the link has no team, since a sprint is named by its iteration path; there is an `Address` for an Azure DevOps Server of one's own, which a browser check uses for a made-up one; the toggle for all subtasks is in the sprint's heading, on a card too, and not in the card's header; which stories are open is forgotten with the page and not kept in `UserSettings`; the order is by `StackRank`, the Agile process's field, so a Scrum project (`BacklogPriority`) comes in the order of ids.

## Step 2: Mortar's own subtasks, with a script

- **Schema**, the next script: `Items.ParentId`, nullable, to `Items.Id`; a rule in the database that a parent has no parent, and that a subtask's owner is its parent's. A subtask has no rows in `ItemProjects`. Deleting a parent deletes its subtasks; `UserData`, `SchemaMappingTests`, `DemoContent` and `UpgradeTests` follow.
- **Access**: a subtask is visible to whoever sees its parent, and changed by whoever changes the parent; the rule goes in `Access`, once.
- **Where it shows**: under its parent alone. The lists, the counts of the sidebar and the inbox leave subtasks out. The search finds one and shows it under its parent. Archiving a parent takes its subtasks with it.
- **Adding**: an add box under an opened parent, "Add a subtask", and in the item's dialog, where subtasks are also ticked, renamed, ordered and deleted. Enter adds and keeps the box, as the other add boxes do, through `ItemService.CaptureAsync` and `CapturedText`, which reads nothing but the title for a subtask.
- **Moving**: a subtask is dragged onto another item to change its parent, and onto the list to become an item of its own; an item with no subtasks is dragged onto another to become its subtask. The row's menu does the same. Through a service method of its own, with a test for two moves that meet, as `ItemPlacementTests` has.
- **Order**: subtasks keep the order they are given, oldest first until they are dragged. That needs a position, so the script has one.

### As built in 0.3.6.0, the first piece

How it works is said beside the code: `SubtaskService`, `Subtask`, `SubtaskRows`, `OpenSubtasks`, `Access.OfTheirOwn`, and the head of `sql/002-subtasks.sql`.

- **Built**: the script, with `ParentId` and `Position`; access through the parent; subtasks under their item in a list and on a card, added, ticked, renamed and deleted there; the count; the toggles for all; deleting an item deletes its subtasks; the demo has some.
- **Different from the plan**: a subtask is added by `SubtaskService.AddAsync`, which takes the text as the title and reads nothing in it, and not by `CaptureAsync`. The database cannot cascade from a table to itself, so the code deletes an item's subtasks with it; an account's items still go in one statement, so `UserData` did not change. The chevron and the plus share one place before the title, which every row keeps, so the titles stay in line in every list. Whoever may change the item deletes a subtask, an editor too, since a subtask cannot be archived. Which items are open is forgotten with the page.
- **The next piece, not built**: moving, with the refusal settled below, and its test of two moves that meet; the order changed by hand; the dialog; the search finding a subtask; the key; "Add a subtask" in a card item's menu, since a card item with no subtasks has no plus; the toggle for all in `UserSettings`; subtasks in the export and the import.

### As built in 0.3.7.0, the second piece

- **Built**: `SubtaskService.MoveUnderAsync` and `MakeItemAsync`, with the refusal as `SubtaskMove`; a subtask dragged onto an item or onto a subtask (`SubtaskDrag`), and its menu, which does the same and the order by hand. Escape closes the box of an item with no subtask; the count on a card is smaller.
- **Different from the plan**: a subtask made an item goes into the projects its parent is in, with no label; nothing is dropped "onto the list" for that, the menu does it. An item made a subtask keeps its star in the database, unseen, and has it back when it is an item again. An archived item is neither made a subtask nor given one by a move.
- **An item made a subtask in a page** came in the third piece, in the item's dialog. A list's rows are not dragged today, and a row's title is a button, which Firefox does not start a drag from; on a card an item is dragged already, to another card, so a drop onto an item there would be read two ways.
- **Still not built**: the dialog; the search finding a subtask; the key; "Add a subtask" for a card item that has none; the toggle for all in `UserSettings`; the export and the import.

### As built in 0.3.8.0, the third piece

- **Built**: `ItemSubtasks`, the dialog's part, with `SubtaskRows` in a third place (`SubtaskPlace`); an item made a subtask from its dialog, over `ItemQueries.GetPossibleParentsAsync`; the search finds an item by a word of its subtask; the key T.
- **Decided by the maintainer (2027-01-01)**: which subtasks are open is not remembered, neither for all nor for one item.
- **Different from the plan**: the search shows the item and not the subtask opened under it. An item is made a subtask in the dialog alone: no row of a list is dragged for it yet.
- **Still not built**: a list's row dragged onto another; "Add a subtask" for a card item that has none; the export and the import.

## The look, for both steps

- **A card**: when an item of the card has subtasks, the card's header gets a toggle that opens all of them, a little indented. A parent shows its count, "0/2", which opens that one item.
- **A list**: a chevron before the title of a row that has subtasks. Its space is kept on every row of a list in which some row has one, so the titles stay in line; a list with none looks as it does today.
- **All at once**: a toggle beside "Select items to act on several at once". It is not remembered.
- **The plus, as Azure DevOps has it**: at the start of a row, shown while the pointer is over the row, while something in it has the focus, and while the row is selected. It opens the add box under that row. On a touch screen, which has no hover, the row's menu has "Add a subtask". A key for it goes in `shortcuts.js` and `ShortcutsDialog`.
- **No second menu of three dots**: the row has its menus already.

## Settled for step 2 (2027-01-01)

- **An item that has notes, labels or several projects is not taken as a subtask**: the drop is refused and says why, so nothing is lost without a word.
- **A done parent keeps showing the count** of its subtasks.
- **A project is linked to sprints that are named.** The user knows which sprint is the current one and brings a new sprint in as time goes; nothing follows "the current sprint" by itself.

## Open

- **A star on a subtask.** Left out above. If it is missed, it is the cheapest of the four to allow.
- **The tables of the link**, after the trial: those of the decisions, with the named sprints of a project.

## Checks each step brings

The build with no warnings and the tests; NDepend; the step in a browser on a database of the session's own, in both modes and at a phone's width. For step 1 the Azure DevOps client is tested against recorded answers with made-up work items, never real ones.

### As built in 0.3.10.0, the last piece of step 2

- A row of a list is dragged onto another (`ItemRow`, through `SubtaskDrag`), and the list shows `SubtaskMove.WhyNot()` when the move was not made.
- A card item with no subtasks opens its box from a plus (`CardItem`).
- The export and the import carry subtasks in the column "Subtask of" (`ItemTransferService`).
- The sprints' tasks stand a step in and answer to the card's header arrow (`ExternalSprintList.Open`, `OnSubtasksChanged`).