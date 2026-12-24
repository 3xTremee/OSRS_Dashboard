using Microsoft.EntityFrameworkCore;

namespace Osrs.Web.Data;

public class CompanionDb(DbContextOptions<CompanionDb> options) : DbContext(options)
{
    public DbSet<Settings> Settings => Set<Settings>();
    public DbSet<HiscoreSnapshot> HiscoreSnapshots => Set<HiscoreSnapshot>();
    public DbSet<ItemPrice> ItemPrices => Set<ItemPrice>();
    public DbSet<SyncState> SyncStates => Set<SyncState>();
    public DbSet<ContentProgress> Progress => Set<ContentProgress>();
    public DbSet<Drop> Drops => Set<Drop>();
    public DbSet<TeamPurple> TeamPurples => Set<TeamPurple>();
    public DbSet<MegaRareCount> MegaRares => Set<MegaRareCount>();
    public DbSet<PastRaids> PastRaids => Set<PastRaids>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Settings>().Property(s => s.Id).ValueGeneratedNever();
        model.Entity<HiscoreSnapshot>(e =>
        {
            e.HasIndex(s => new { s.PlayerName, s.TakenAt });
            e.HasMany(s => s.Skills).WithOne().HasForeignKey(s => s.SnapshotId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(s => s.Activities).WithOne().HasForeignKey(a => a.SnapshotId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<ItemPrice>().HasIndex(p => new { p.ItemId, p.TakenAt });
        model.Entity<Drop>().HasIndex(d => d.ContentSlug);
        model.Entity<PastRaids>().HasIndex(p => new { p.PeriodStart, p.TeamSize }).IsUnique();
    }
}
