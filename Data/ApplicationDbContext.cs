using Microsoft.EntityFrameworkCore;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<EIDCard> EIDCards { get; set; }
    public DbSet<EIDCardLog> EIDCardLogs { get; set; }
    public DbSet<AutoFillFields> AutoFillFields { get; set; }
    public DbSet<APIFields> APIFields { get; set; }
    public DbSet<PostingResultLogs> PostingResultLogs { get; set; }

    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker
            .Entries()
            .Where(e =>
                e.Entity is EIDCard
                && (e.State == EntityState.Added || e.State == EntityState.Modified)
            );

        foreach (var entry in entries)
        {
            if (entry.Entity is EIDCard eidCard)
            {
                if (entry.State == EntityState.Added)
                {
                    eidCard.CreatedTime = DateTime.UtcNow;
                }
                eidCard.UpdateTimestamp();
            }
        }
    }
}
