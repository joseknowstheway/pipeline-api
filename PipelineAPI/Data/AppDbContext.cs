using Microsoft.EntityFrameworkCore;
using PipelineAPI.Data.Entities;

namespace PipelineAPI.Data;

/// <summary>
/// EF Core database context. The single point of contact between the
/// application and the database — only the repository layer touches it.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Note> Notes => Set<Note>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // A user's contact emails are unique to that user, not globally —
        // two different users may each have a contact with the same email.
        modelBuilder.Entity<Contact>()
            .HasIndex(c => new { c.Email, c.OwnerId })
            .IsUnique();

        // Store the pipeline stage as its string name so the database is
        // human-readable without a lookup table or a mental int->name map.
        modelBuilder.Entity<Contact>()
            .Property(c => c.Stage)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Login lookups are by email, so the user email is globally unique.
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Deleting a contact removes all of its notes in one operation.
        modelBuilder.Entity<Note>()
            .HasOne(n => n.Contact)
            .WithMany(c => c.Notes)
            .HasForeignKey(n => n.ContactId)
            .OnDelete(DeleteBehavior.Cascade);

        // Deleting a user removes all of their contacts (which cascade to notes).
        modelBuilder.Entity<Contact>()
            .HasOne(c => c.Owner)
            .WithMany(u => u.Contacts)
            .HasForeignKey(c => c.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
