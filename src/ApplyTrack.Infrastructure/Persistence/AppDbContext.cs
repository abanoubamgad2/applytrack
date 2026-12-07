using ApplyTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ApplyTrack.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<JobApplication> JobApplications => Set<JobApplication>();

    public DbSet<Interview> Interviews => Set<Interview>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.ToTable("Users");
            user.HasKey(u => u.Id);
            user.Property(u => u.Email).IsRequired().HasMaxLength(256);
            user.HasIndex(u => u.Email).IsUnique();
            user.Property(u => u.PasswordHash).IsRequired().HasMaxLength(512);
        });

        modelBuilder.Entity<JobApplication>(application =>
        {
            application.ToTable("JobApplications");
            application.HasKey(a => a.Id);
            application.Property(a => a.Company).IsRequired().HasMaxLength(200);
            application.Property(a => a.RoleTitle).IsRequired().HasMaxLength(200);
            application.Property(a => a.JobLink).HasMaxLength(1000);
            application.Property(a => a.Source).HasMaxLength(100);
            application.Property(a => a.Notes).HasMaxLength(4000);
            application.Property(a => a.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            application.Property(a => a.AppliedDate).IsRequired();

            // The two queries the list endpoint actually runs: filter by status, filter by date.
            application.HasIndex(a => new { a.UserId, a.Status });
            application.HasIndex(a => new { a.UserId, a.AppliedDate });

            application.HasOne(a => a.User)
                .WithMany(u => u.Applications)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Interview>(interview =>
        {
            interview.ToTable("Interviews");
            interview.HasKey(i => i.Id);
            interview.Property(i => i.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            interview.Property(i => i.Notes).HasMaxLength(4000);
            interview.HasIndex(i => new { i.JobApplicationId, i.ScheduledAt });

            interview.HasOne(i => i.JobApplication)
                .WithMany(a => a.Interviews)
                .HasForeignKey(i => i.JobApplicationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // SQLite has no native DateTimeOffset type and cannot ORDER BY the text it stores by default.
        // Keeping the instants as UTC ticks lets the database sort them, which the list endpoints need.
        // This conversion is SQLite-only, so swapping the provider keeps the natural column types.
        if (Database.IsSqlite())
        {
            var utcTicks = new ValueConverter<DateTimeOffset, long>(
                value => value.UtcTicks,
                value => new DateTimeOffset(value, TimeSpan.Zero));

            modelBuilder.Entity<User>().Property(u => u.CreatedAtUtc).HasConversion(utcTicks);
            modelBuilder.Entity<JobApplication>().Property(a => a.CreatedAtUtc).HasConversion(utcTicks);
            modelBuilder.Entity<JobApplication>().Property(a => a.UpdatedAtUtc).HasConversion(utcTicks);
            modelBuilder.Entity<Interview>().Property(i => i.ScheduledAt).HasConversion(utcTicks);
            modelBuilder.Entity<Interview>().Property(i => i.CreatedAtUtc).HasConversion(utcTicks);
        }
    }
}
