using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Mortar.Domain;

namespace Mortar.Infrastructure;

/// <summary>
/// Mortar's database. The schema is the hand-written scripts under <c>sql/</c>; this class maps it, and holds
/// the reads that ask SQL Server for what LINQ has no word for, a lock.
/// </summary>
public class MortarDbContext(DbContextOptions<MortarDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<User> Users => Set<User>();

    public DbSet<UserLogin> UserLogins => Set<UserLogin>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();

    public DbSet<ProjectInvitation> ProjectInvitations => Set<ProjectInvitation>();

    public DbSet<Label> Labels => Set<Label>();

    public DbSet<View> Views => Set<View>();

    public DbSet<CardArrangement> CardArrangements => Set<CardArrangement>();

    public DbSet<Item> Items => Set<Item>();

    public DbSet<ItemProject> ItemProjects => Set<ItemProject>();

    public DbSet<ItemProjectLabel> ItemProjectLabels => Set<ItemProjectLabel>();

    public DbSet<ItemStar> ItemStars => Set<ItemStar>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    /// <summary>
    /// A project read so that its row stays locked until the transaction ends, which the caller must have begun.
    /// Whoever reads it this way waits for everybody else who did, and no plain read waits: it is SQL Server's
    /// update lock. A project that is gone gives nothing.
    /// </summary>
    public IQueryable<Project> LockedProject(int projectId) =>
        Projects.FromSql($"SELECT * FROM dbo.Projects WITH (UPDLOCK, ROWLOCK) WHERE Id = {projectId}");

    /// <summary>
    /// Every project of an owner, the inbox included, read locked in the same way.
    /// </summary>
    public IQueryable<Project> LockedProjectsOf(int ownerId) =>
        Projects.FromSql($"SELECT * FROM dbo.Projects WITH (UPDLOCK, ROWLOCK) WHERE OwnerId = {ownerId}");

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>()
            .HavePrecision(3);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.DisplayName).HasMaxLength(200);
            user.Property(u => u.Email).HasMaxLength(320);
            user.Property(u => u.AvatarUrl).HasMaxLength(2000);

            // One JSON object in the Settings column; a colour and every other enum is stored by its name.
            user.ComplexProperty(u => u.Settings, settings =>
            {
                settings.ToJson();
                settings.Property(s => s.PrimaryColour).HasConversion<string>();
                settings.Property(s => s.CardLabels).HasConversion<string>();
                settings.Property(s => s.CardLayout).HasConversion<string>();
                settings.Property(s => s.Density).HasConversion<string>();
                settings.Property(s => s.Season).HasConversion<string>();
                settings.ComplexCollection(s => s.ViewCardLayouts, layout => layout.Property(l => l.Layout).HasConversion<string>());
            });
        });

        modelBuilder.Entity<UserLogin>(login =>
        {
            login.HasKey(l => new { l.Provider, l.ProviderKey });
            login.Property(l => l.Provider).HasMaxLength(50);
            login.Property(l => l.ProviderKey).HasMaxLength(200);
            login.HasOne(l => l.User).WithMany(u => u.Logins).HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Project>(project =>
        {
            project.Property(p => p.Name).HasMaxLength(Project.NameMaxLength);
            project.Property(p => p.Colour).HasConversion<string>().HasMaxLength(20);
            project.HasOne(p => p.Owner).WithMany(u => u.Projects).HasForeignKey(p => p.OwnerId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ProjectMember>(member =>
        {
            member.HasKey(m => new { m.ProjectId, m.UserId });
            member.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);
            member.HasOne(m => m.Project).WithMany(p => p.Members).HasForeignKey(m => m.ProjectId).OnDelete(DeleteBehavior.Cascade);
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProjectInvitation>(invitation =>
        {
            invitation.Property(i => i.TokenHash).HasColumnType("binary(32)");
            invitation.Property(i => i.Role).HasConversion<string>().HasMaxLength(20);
            invitation.HasOne(i => i.Project).WithMany().HasForeignKey(i => i.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<View>(view =>
                {
                    view.Property(v => v.Name).HasMaxLength(View.NameMaxLength);
                    view.HasOne(v => v.Owner).WithMany().HasForeignKey(v => v.OwnerId).OnDelete(DeleteBehavior.NoAction);

                    view.HasMany(v => v.Projects).WithMany(p => p.Views).UsingEntity(
                        "ViewProjects",
                        right => right.HasOne(typeof(Project)).WithMany().HasForeignKey("ProjectId").OnDelete(DeleteBehavior.Cascade),
                        left => left.HasOne(typeof(View)).WithMany().HasForeignKey("ViewId").OnDelete(DeleteBehavior.Cascade),
                        join => join.HasKey("ViewId", "ProjectId"));
                });

        modelBuilder.Entity<CardArrangement>(arrangement =>
        {
            // Every write to an arrangement depends on what it read, so the version is EF Core's concurrency token
            // here: a save over a row that changed meanwhile is refused, and the move is applied again.
            arrangement.Property(a => a.Version).IsRowVersion();

            arrangement.HasOne<User>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
            arrangement.HasOne<View>().WithMany().HasForeignKey(a => a.ViewId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Label.NameMaxLength);
            label.Property(l => l.Colour).HasConversion<string>().HasMaxLength(20);
            label.HasOne(l => l.Project).WithMany(p => p.Labels).HasForeignKey(l => l.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Item>(item =>
        {
            item.Property(i => i.Title).HasMaxLength(Item.TitleMaxLength);

            // The database writes the version, and it is read back after every save. It is no concurrency token:
            // only a change that depends on what it read compares it, by itself, so a tick is never refused.
            item.Property(i => i.Version).HasColumnType("rowversion").ValueGeneratedOnAddOrUpdate();

            item.HasOne(i => i.Owner).WithMany().HasForeignKey(i => i.OwnerId).OnDelete(DeleteBehavior.NoAction);
            item.HasOne(i => i.CreatedBy).WithMany().HasForeignKey(i => i.CreatedById).OnDelete(DeleteBehavior.NoAction);

            // A subtask and its parent. The database's key says more than this does, that the parent has the same
            // owner and no parent of its own, through two computed columns that are not mapped.
            item.HasOne(i => i.Parent).WithMany(i => i.Subtasks).HasForeignKey(i => i.ParentId).OnDelete(DeleteBehavior.NoAction);
        });

        // An item's place in a project. Each of its two keys names the owner beside the item or the project, and
        // both read the one OwnerId, so the database refuses an item in a project of another owner than its own.
        modelBuilder.Entity<ItemProject>(placement =>
        {
            placement.HasKey(p => new { p.ItemId, p.ProjectId });

            placement.HasOne(p => p.Item).WithMany(i => i.Placements)
                .HasForeignKey(p => new { p.ItemId, p.OwnerId })
                .HasPrincipalKey(i => new { i.Id, i.OwnerId })
                .OnDelete(DeleteBehavior.Cascade);

            placement.HasOne(p => p.Project).WithMany(p => p.Placements)
                .HasForeignKey(p => new { p.ProjectId, p.OwnerId })
                .HasPrincipalKey(p => new { p.Id, p.OwnerId })
                .OnDelete(DeleteBehavior.Cascade);
        });

        // A label on an item in a project. One key says that the item is in the project, and the label goes with
        // that placement; the other says that the label is the project's. That one has no cascade in the database,
        // which refuses a second way from a project to a row here: whoever deletes a label takes it off its items first.
        modelBuilder.Entity<ItemProjectLabel>(use =>
        {
            use.HasKey(u => new { u.ItemId, u.ProjectId, u.LabelId });

            use.HasOne(u => u.Placement).WithMany(p => p.Labels)
                .HasForeignKey(u => new { u.ItemId, u.ProjectId })
                .OnDelete(DeleteBehavior.Cascade);

            use.HasOne(u => u.Label).WithMany(l => l.Uses)
                .HasForeignKey(u => new { u.ProjectId, u.LabelId })
                .HasPrincipalKey(l => new { l.ProjectId, l.Id })
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<ItemStar>(star =>
        {
            star.HasKey(s => new { s.ItemId, s.UserId });
            star.HasOne(s => s.Item).WithMany(i => i.Stars).HasForeignKey(s => s.ItemId).OnDelete(DeleteBehavior.Cascade);
            star.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}