using System.Globalization;

namespace Mortar.Services;

/// <summary>
/// Takes the user's items out of Mortar as one CSV file and takes such a file in again. A row is an item: its
/// title, its notes, whether it is done, archived and starred, its projects and its labels by name, and when
/// it was made.
/// </summary>
public class ItemTransferService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
    internal const int MaxRows = 5000;

    private const string Title = "Title";
    private const string Notes = "Notes";
    private const string Done = "Done";
    private const string Archived = "Archived";
    private const string Starred = "Starred";
    private const string Projects = "Projects";
    private const string Labels = "Labels";
    private const string Created = "Created";
    private const string Yes = "yes";
    private const string CreatedFormat = "yyyy-MM-ddTHH:mm:ssZ";

    private static readonly string[] _columns = [Title, Notes, Done, Archived, Starred, Projects, Labels, Created];

    /// <summary>
    /// Returns every item the user owns as CSV, oldest first, the archived ones too. What others share with
    /// the user is theirs and is left out. An item in the inbox alone has no project.
    /// </summary>
    public async Task<string> GetCsvAsync(CancellationToken token = default)
    {
        var userId = currentUser.GetId();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var items = await context.Items
            .AsNoTracking()
            .Where(item => item.OwnerId == userId)
            .WithPlacesFor(userId)
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .ToListAsync(token);

        return Csv.Write(items.Select(item => RowOf(item.ToSummary(userId))).Prepend(_columns));
    }

    /// <summary>
    /// Adds an item for every row of a CSV file in the format of <see cref="GetCsvAsync"/>; only the title is
    /// needed. A project that the user has none of by that name is made, and so is a label in the item's
    /// first project. Nothing is matched with what is there: importing a file twice adds its items twice.
    /// A row that cannot be an item is left out and named in the result.
    /// </summary>
    public async Task<ImportResult> ImportAsync(string csv, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(csv);

        if (currentUser.GetIdForWriting() is not { } userId) return ImportResult.Nothing;

        var rows = Csv.Read(csv);

        if (rows.Count == 0) return ImportResult.Refused("The file is empty.");

        var columns = rows[0]
            .Select((name, index) => (Name: name.Trim(), Index: index))
            .Where(column => column.Name.Length > 0)
            .DistinctBy(column => column.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(column => column.Name, column => column.Index, StringComparer.OrdinalIgnoreCase);

        if (!columns.ContainsKey(Title)) return ImportResult.Refused("The file has no Title column. Export your items to see the format.");
        if (rows.Count - 1 > MaxRows) return ImportResult.Refused($"The file has {rows.Count - 1} rows, and one import takes {MaxRows} at most. Split it into several files.");

        await using var context = await contextFactory.CreateDbContextAsync(token);

        await using var transaction = await context.Database.BeginTransactionAsync(token);

        // The user's own projects, the inbox among them: an imported item goes to no project of somebody else.
        // They are read locked, so that none is deleted while items are added to it.
        var projects = await context.LockedProjectsOf(userId).Include(project => project.Labels).ToListAsync(token);
        var import = new Import(context, projects, userId, timeProvider.GetUtcNow().UtcDateTime);

        for (var index = 1; index < rows.Count; index++)
        {
            import.Add(new Row(columns, rows[index], index + 1));
        }

        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        if (import.ItemCount > 0)
        {
            changes.Notify(DataChange.Projects);
            changes.Notify(DataChange.ItemCaptured);
        }

        return new ImportResult(import.ItemCount, import.ProjectCount, import.Problems);
    }

    // An item's own row is read through its summary, which names its projects and its labels as the user sees them.
    private static string[] RowOf(ItemSummary item) =>
    [
        item.Title,
        item.Body,
        item.IsDone ? Yes : "",
        item.IsArchived ? Yes : "",
        item.IsStarred ? Yes : "",
        string.Join("; ", item.Projects.Where(project => !project.IsInbox).Select(project => project.Name).Order()),
        string.Join("; ", item.Labels.Select(label => label.Name).Distinct().Order()),
        item.CreatedAt.ToString(CreatedFormat, CultureInfo.InvariantCulture)
    ];

    // A row of the file with the columns its first row named, and its number as a spreadsheet counts it.
    private sealed record Row(Dictionary<string, int> Columns, List<string> Cells, int Number)
    {
        internal string this[string column] => Columns.TryGetValue(column, out var index) && index < Cells.Count ? Cells[index].Trim() : "";

        internal bool Says(string column) => this[column].ToLowerInvariant() is Yes or "y" or "true" or "1" or "x";

        // Several names in one cell stand apart by semicolons.
        internal string[] Names(string column) => this[column].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    // One import as it goes: what it has added so far, and the user's projects, with those it made.
    private sealed class Import
    {
        private readonly MortarDbContext _context;
        private readonly List<Project> _projects;
        private readonly int _userId;
        private readonly DateTime _now;

        internal Import(MortarDbContext context, List<Project> projects, int userId, DateTime now)
        {
            _context = context;
            _projects = projects;
            _userId = userId;
            _now = now;
        }

        internal int ItemCount { get; private set; }

        internal int ProjectCount { get; private set; }

        internal List<string> Problems { get; } = [];

        internal void Add(Row row)
        {
            if (ProblemOf(row) is { } problem)
            {
                Problems.Add($"Row {row.Number}: {problem}");

                return;
            }

            var item = new Item
            {
                OwnerId = _userId,
                CreatedById = _userId,
                Title = row[Title],
                Body = row[Notes],
                IsDone = row.Says(Done),
                IsArchived = row.Says(Archived),
                CreatedAt = CreatedOf(row),
                UpdatedAt = _now
            };

            // The projects the row names, or the inbox when it names none.
            var places = ItemPlaces.Place(item, ProjectsOf(row), _projects.Single(project => project.IsInbox));
            PutLabelsOn(item, row, places);

            if (row.Says(Starred)) item.Stars.Add(new ItemStar { UserId = _userId });

            _context.Items.Add(item);
            ItemCount++;
        }

        private static string? ProblemOf(Row row)
        {
            if (row[Title].Length == 0) return "it has no title.";
            if (row[Title].Length > Item.TitleMaxLength) return $"its title is longer than {Item.TitleMaxLength} characters.";
            if (row[Notes].Length > Item.BodyMaxLength) return $"its notes are longer than {Item.BodyMaxLength} characters.";
            if (row.Names(Projects).Any(name => name.Length > Project.NameMaxLength)) return $"a project name is longer than {Project.NameMaxLength} characters.";
            if (row.Names(Labels).Any(name => name.Length > Label.NameMaxLength)) return $"a label name is longer than {Label.NameMaxLength} characters.";

            return null;
        }

        // The projects the row names, made where the user has none of that name.
        private List<Project> ProjectsOf(Row row)
        {
            var places = new List<Project>();

            foreach (var name in row.Names(Projects).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var project = _projects.Find(project => !project.IsInbox && project.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

                if (project is null)
                {
                    project = new Project { OwnerId = _userId, Name = name, CreatedAt = _now };
                    project.Labels.AddRange(DefaultLabels.Create());

                    _context.Projects.Add(project);
                    _projects.Add(project);
                    ProjectCount++;
                }

                places.Add(project);
            }

            return places;
        }

        // A label is one of the item's projects', and goes on the item there: in the first of them that has the
        // name, or as a new label in the first.
        private static void PutLabelsOn(Item item, Row row, List<Project> places)
        {
            foreach (var name in row.Names(Labels).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var project = places.Find(project => project.Labels.Exists(label => IsNamed(label, name))) ?? places[0];
                var label = project.Labels.Find(label => IsNamed(label, name));

                if (label is null)
                {
                    label = new Label { Name = name, Colour = Label.DefaultColour };
                    project.Labels.Add(label);
                }

                ItemPlaces.PutOn(item, project, label);
            }
        }

        private static bool IsNamed(Label label, string name) => label.Name.Equals(name, StringComparison.OrdinalIgnoreCase);

        // The time the file gives, when it is one and not in the future; otherwise now.
        private DateTime CreatedOf(Row row) =>
            DateTime.TryParse(row[Created], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var created) && created <= _now && created.Year >= 1900
                ? created
                : _now;
    }
}