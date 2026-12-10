using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace XemuManager.Core.Data;

/// <summary>The door to the database. Each DbSet is a table.</summary>
public class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : DbContext(options)
{
    public DbSet<SavedPath> Paths => Set<SavedPath>();
    public DbSet<GameEntry> Games => Set<GameEntry>();
    public DbSet<GameProfile> Profiles => Set<GameProfile>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<SavedPath>(path =>
        {
            path.HasKey(p => new { p.Path, p.Kind });
            // Windows paths ignore upper/lower case, so the database does too
            path.Property(p => p.Path).UseCollation("NOCASE");
        });

        model.Entity<GameProfile>().HasKey(p => p.Key);

        model.Entity<GameEntry>(game =>
        {
            game.HasKey(g => g.FilePath);
            game.Property(g => g.FilePath).UseCollation("NOCASE");
        });
    }
}

/// <summary>Only used by the "dotnet ef migrations" command.</summary>
public class LibraryDbContextFactory : IDesignTimeDbContextFactory<LibraryDbContext>
{
    public LibraryDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<LibraryDbContext>().UseSqlite("Data Source=design.db").Options);
}
