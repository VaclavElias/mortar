namespace Mortar.Services;

/// <summary>
/// What the demo user owns: projects, labels, views and items that show what Mortar does. It is code, so it
/// follows the model: a new required column is given its value here, and the demo's tests fail until it is.
/// Change <see cref="Version"/> with the content, and a running demo is replaced at the next start.
/// </summary>
internal sealed class DemoContent
{
    /// <summary>
    /// The provider of the demo user's login; its key is <see cref="Version"/>.
    /// </summary>
    internal const string Provider = "demo";

    internal const string Version = "4";

    private readonly DateTime _now;
    private readonly Project _inbox;

    private DemoContent(DateTime now)
    {
        _now = now;

        User = new User { DisplayName = "Demo visitor", Email = "demo@mortar.invalid", CreatedAt = now };
        User.Logins.Add(new UserLogin { Provider = Provider, ProviderKey = Version });

        _inbox = InboxProject.Create(now);
        User.Projects.Add(_inbox);
    }

    /// <summary>
    /// The demo user with its login and its projects, the inbox included. The items and the views are not
    /// reachable from it, so they are added to the context beside it.
    /// </summary>
    internal User User { get; }

    internal List<Item> Items { get; } = [];

    internal List<View> Views { get; } = [];

    /// <summary>
    /// Builds the content as one graph that is not saved yet. An item's age is counted back from <paramref name="now"/>.
    /// </summary>
    internal static DemoContent Create(DateTime now)
    {
        var content = new DemoContent(now);

        var household = content.AddProject("Household", Colour.Park);
        var shopping = content.AddProject("Shopping", Colour.Plane, ("groceries", Colour.Park), ("hardware", Colour.Slate));
        var homeDiy = content.AddProject("Home DIY", Colour.Brick);
        var cabin = content.AddProject("The cabin", Colour.Canopy);
        var website = content.AddProject("Website relaunch", Colour.Sky, ("bug", Colour.Ivy), ("design", Colour.Canopy));
        var lisbon = content.AddProject("Lisbon with friends", Colour.Leaf, ("booked", Colour.Park));
        var reading = content.AddProject("Reading", Colour.Slate);

        content.AddView("Home", household, shopping, homeDiy, cabin);
        content.AddView("Work", website);
        content.AddView("This week", household, website, lisbon);

        content.AddInboxItems();
        content.AddHouseholdItems(household);
        content.AddShoppingItems(shopping, homeDiy, cabin);
        content.AddHomeDiyItems(homeDiy);
        content.AddCabinItems(cabin, lisbon);
        content.AddWebsiteItems(website);
        content.AddLisbonItems(lisbon, shopping);
        content.AddReadingItems(reading);

        return content;
    }

    private void AddInboxItems()
    {
        Add("Call the dentist about Thursday's appointment", 0, [_inbox], ["urgent"]);
        Add("A shared calendar for the cabin?", 1, [_inbox], ["idea"]);
        Add("Renew the library card", 2, [_inbox]);
        Add("Reply to Marta about the summer", 3, [_inbox], ["waiting"]);
        Add("Find the bike pump", 5, [_inbox]);
        Add("Look into a cheaper phone contract", 9, [_inbox], ["someday"]);
    }

    private void AddHouseholdItems(Project household)
    {
        Add("Sort the recycling for Thursday", 0, [household]);
        Add("Pay the water bill", 1, [household], ["urgent"], isStarred: true);
        AddSubtasks(Add("Book the boiler service", 2, [household]), ("Find last year's invoice", true), ("Ring for a date", false));
        Add("Send the electricity meter reading", 3, [household]);
        Add("Renew the home insurance", 4, [household], isStarred: true, body: """
            Three quotes so far. The renewal date is the 28th.

            | Insurer | A year | Excess |
            |---|---|---|
            | The one we have | £412 | £250 |
            | Harbour Mutual | £365 | £350 |
            | Northgate | £389 | £200 |

            Ask whether the bikes in the shed are covered.
            """);
        Add("Defrost the freezer", 6, [household], ["someday"]);
        Add("Fix a date with the chimney sweep", 7, [household], ["waiting"]);
        Add("Take the winter coats to the cleaner", 8, [household]);
        Add("Change the smoke alarm batteries", 10, [household], isDone: true);
        Add("Clean the oven", 12, [household]);
        Add("Register to vote at the new address", 15, [household], isDone: true);
        Add("Update the emergency numbers on the fridge", 20, [household], isDone: true);
        Add("Cancel the old broadband", 25, [household], isDone: true, isArchived: true);
    }

    private void AddShoppingItems(Project shopping, Project homeDiy, Project cabin)
    {
        Add("Oat milk and coffee", 0, [shopping], ["groceries"]);
        Add("Vegetables for the week", 1, [shopping], ["groceries"]);
        Add("A birthday present for Tom", 2, [shopping], ["idea"], isStarred: true);
        Add("White paint, five litres", 3, [shopping, homeDiy], ["hardware"]);
        Add("Sandpaper and filler", 3, [shopping, homeDiy], ["hardware"]);
        Add("Firelighters and matches", 4, [shopping, cabin]);
        Add("Light bulbs for the hallway", 5, [shopping], ["hardware"]);
        Add("Olive oil", 6, [shopping], ["groceries"], isDone: true);
        Add("Dishwasher tablets", 7, [shopping], ["groceries"], isDone: true);
        Add("A new doormat", 9, [shopping]);
        Add("Batteries, AA and AAA", 11, [shopping], ["hardware"], isDone: true);
        Add("Wrapping paper", 13, [shopping], ["someday"]);
    }

    private void AddHomeDiyItems(Project homeDiy)
    {
        AddSubtasks(Add("Fix the dripping tap in the bathroom", 1, [homeDiy], ["urgent"]), ("Buy a washer", true), ("Turn the water off", false), ("Fit the washer", false));
        Add("Paint the hallway", 2, [homeDiy], isStarred: true, body: """
            A weekend's work, in this order:

            - [x] Move the coats and the shoe rack
            - [x] Fill the cracks by the door
            - [ ] Sand and wipe down
            - [ ] Two coats on the walls
            - [ ] The skirting boards last

            The paint and the filler are on the **Shopping** list too.
            """);
        Add("Borrow a ladder from next door", 3, [homeDiy], isDone: true);
        Add("Bleed the radiators", 4, [homeDiy]);
        Add("Measure the windows for blinds", 5, [homeDiy], ["waiting"]);
        Add("Put up the shelves in the study", 6, [homeDiy]);
        Add("Oil the squeaky door hinges", 8, [homeDiy], isDone: true);
        Add("Seal round the bath again", 10, [homeDiy]);
        Add("Clear the gutters", 12, [homeDiy], isDone: true);
        Add("Hang the pictures in the living room", 14, [homeDiy], ["someday"]);
        Add("Replace the cracked tile in the kitchen", 16, [homeDiy]);
        Add("Draught-proof the front door", 18, [homeDiy], ["idea"]);
    }

    private void AddCabinItems(Project cabin, Project lisbon)
    {
        Add("Check the roof after the storm", 1, [cabin]);
        Add("Order firewood before the frost", 2, [cabin], ["urgent"]);
        Add("A weekend at the cabin with the Lisbon group", 4, [cabin, lisbon], isStarred: true);
        Add("Drain the water pipes for the winter", 6, [cabin]);
        Add("Pay the cabin's electricity bill", 7, [cabin], isDone: true);
        Add("Bring the spare blankets", 9, [cabin]);
        Add("Sharpen the axe", 11, [cabin], ["someday"]);
        Add("Keep the mice out of the pantry", 13, [cabin]);
        Add("Leave a spare key with the neighbours", 15, [cabin], ["waiting"]);
        Add("Repaint the window frames", 20, [cabin], ["idea"]);
        Add("Mend the plank on the jetty", 22, [cabin], isDone: true);
    }

    private void AddWebsiteItems(Project website)
    {
        Add("Review the designs for the pricing page", 0, [website], ["design"]);
        Add("Write the new home page", 1, [website], isStarred: true);
        Add("The menu does not open on a small screen", 2, [website], ["bug", "urgent"]);
        Add("The contact form sends two emails", 3, [website], ["bug"]);
        Add("Redirect the old addresses", 4, [website], body: """
            Every old address needs a new home, or search engines lose the pages.

            | Old | New |
            |---|---|
            | `/about-us.html` | `/about` |
            | `/services/all` | `/what-we-do` |
            | `/news/*` | `/blog/*` |

            How a permanent redirect works: [301 on MDN](https://developer.mozilla.org/en-US/docs/Web/HTTP/Status/301).
            """);
        Add("Choose the photographs", 5, [website], ["design", "waiting"]);
        Add("Check the colour contrast in dark mode", 6, [website], ["design"]);
        Add("The launch checklist", 7, [website], isStarred: true, body: """
            - [x] Agree the date
            - [x] Move the blog posts
            - [ ] Redirects tested
            - [ ] Forms tested on a phone
            - [ ] Someone who has never seen it reads every page
            - [ ] Tell the newsletter
            """);
        Add("Count visits without cookies", 8, [website], ["idea"]);
        Add("Pictures load slowly on a first visit", 9, [website], ["bug"]);
        Add("Move the blog posts", 10, [website], isDone: true);
        Add("Write the \"not found\" page", 11, [website], ["someday"]);
        Add("Agree the launch date with the team", 12, [website], isDone: true);
        Add("Back up the old site", 18, [website], isDone: true, isArchived: true);
    }

    private void AddLisbonItems(Project lisbon, Project shopping)
    {
        Add("Split the costs", 1, [lisbon], body: """
            Six of us, four nights.

            | What | Each |
            |---|---|
            | The flat | €140 |
            | Dinner on Saturday | €45 |
            | The day in Sintra | €30 |
            """);
        Add("A table for dinner on Saturday", 2, [lisbon]);
        Add("Book the flights", 3, [lisbon], ["urgent"], isStarred: true);
        Add("Travel insurance", 4, [lisbon]);
        Add("A flat near Alfama for six", 5, [lisbon], ["waiting"]);
        Add("A day in Sintra", 6, [lisbon], ["idea"], body: """
            By train from Rossio, about forty minutes.

            - The Pena Palace, early, before the queues
            - Lunch in the old town
            - The Moorish Castle if the legs allow

            More: [Sintra on Wikipedia](https://en.wikipedia.org/wiki/Sintra).
            """);
        Add("Tram 28, early in the morning", 7, [lisbon], ["someday"]);
        Add("Check that the passports are in date", 8, [lisbon], isDone: true);
        Add("Sunscreen and plug adaptors", 9, [lisbon, shopping]);
        Add("Ask everyone for their dates", 10, [lisbon], ["booked"], isDone: true);
    }

    private void AddReadingItems(Project reading)
    {
        Add("Finish \"The Remains of the Day\"", 1, [reading], isStarred: true);
        Add("Return the library books", 2, [reading], ["urgent"]);
        Add("Start the book club's choice", 3, [reading]);
        Add("An article on how habits form", 5, [reading], ["someday"]);
        Add("Books for the holiday", 6, [reading], ["idea"], body: """
            1. Something long for the flight
            2. A crime novel for the beach
            3. Poems, because they weigh nothing
            """);
        Add("Ask Sam for the crime novel back", 8, [reading], ["waiting"]);
        Add("\"Middlemarch\", the first part", 14, [reading], isDone: true);
        Add("Sort the shelf by the door", 20, [reading], ["someday"]);
    }

    // A project has the default labels and then its own. Each is made a minute after the one before, and the
    // demo arranges nothing, so the cards are dealt in the order the projects are added here.
    private Project AddProject(string name, Colour colour, params (string Name, Colour Colour)[] ownLabels)
    {
        var project = new Project { Name = name, Colour = colour, CreatedAt = _now.AddDays(-30).AddMinutes(User.Projects.Count) };
        project.Labels.AddRange(DefaultLabels.Create());
        project.Labels.AddRange(ownLabels.Select(label => new Label { Name = label.Name, Colour = label.Colour }));

        User.Projects.Add(project);

        return project;
    }

    private void AddView(string name, params Project[] projects)
    {
        var view = new View { Owner = User, Name = name };
        view.Projects.AddRange(projects);

        Views.Add(view);
    }

    // A label is named, and found in the item's own projects: no other label can go on an item, and it goes on
    // in the first of them that has it.
    // Items of one day keep the order they are written in, the first the newest. A done item was ticked half-way
    // between the day it was added and now, and an archived one put away later still.
    private Item Add(string title, int daysAgo, Project[] projects, string[]? labels = null, bool isDone = false, bool isStarred = false, bool isArchived = false, string body = "")
    {
        var createdAt = _now.AddDays(-daysAgo).AddMinutes(-Items.Count);
        var age = _now - createdAt;
        DateTime? doneAt = isDone ? createdAt + (age / 2) : null;
        DateTime? archivedAt = isArchived ? createdAt + (age * 0.75) : null;

        var item = new Item { Owner = User, CreatedBy = User, Title = title, Body = body, DoneAt = doneAt, ArchivedAt = archivedAt, CreatedAt = createdAt, UpdatedAt = archivedAt ?? doneAt ?? createdAt };
        var places = ItemPlaces.Place(item, projects, _inbox);

        if (isStarred) item.Stars.Add(new ItemStar { User = User });

        foreach (var labelName in labels ?? [])
        {
            var project = places.Find(project => project.Labels.Exists(label => label.Name == labelName))
                ?? throw new InvalidOperationException($"The demo item \"{title}\" asks for the label \"{labelName}\", which none of its projects has.");

            ItemPlaces.PutOn(item, project, project.Labels.First(label => label.Name == labelName));
        }

        Items.Add(item);

        return item;
    }

    // An item's subtasks, from the top, each with whether it is ticked. They are saved with their item.
    private void AddSubtasks(Item item, params (string Title, bool IsDone)[] subtasks)
    {
        foreach (var (title, isDone) in subtasks)
        {
            item.Subtasks.Add(new Item { Owner = User, CreatedBy = User, Title = title, Position = item.Subtasks.Count + 1, DoneAt = isDone ? item.UpdatedAt : null, CreatedAt = item.CreatedAt, UpdatedAt = item.UpdatedAt });
        }
    }
}