using BlitzDeutsch.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BlitzDeutsch.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<WordEntry> WordEntries => Set<WordEntry>();
    public DbSet<PlaySession> PlaySessions => Set<PlaySession>();
    public DbSet<PlayQuestion> PlayQuestions => Set<PlayQuestion>();
    public DbSet<WordInsight> WordInsights => Set<WordInsight>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.UserName).IsUnique();
            entity.Property(u => u.UserName)
                .HasMaxLength(100)
                .IsRequired();
            entity.Property(u => u.PasswordHash)
                .HasMaxLength(200)
                .IsRequired();
        });

        modelBuilder.Entity<WordEntry>(entity =>
        {
            entity.HasKey(w => w.Id);
            entity.Property(w => w.German)
                .HasMaxLength(200)
                .IsRequired();
            entity.Property(w => w.Pronunciation)
                .HasMaxLength(200)
                .IsRequired();
            entity.Property(w => w.English)
                .HasMaxLength(400)
                .IsRequired();

            entity.HasIndex(w => w.German)
                .IsUnique();
        });

        modelBuilder.Entity<PlaySession>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.CreatedDate)
                .IsRequired();

            entity.HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlayQuestion>(entity =>
        {
            entity.HasKey(q => q.Id);

            entity.HasOne(q => q.PlaySession)
                .WithMany(s => s.Questions)
                .HasForeignKey(q => q.PlaySessionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(q => q.WordEntry)
                .WithMany()
                .HasForeignKey(q => q.WordEntryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(q => new { q.PlaySessionId, q.QuestionNumber });
        });

        modelBuilder.Entity<WordInsight>(entity =>
        {
            entity.HasKey(wi => wi.Id);

            entity.HasOne(wi => wi.WordEntry)
                .WithMany()
                .HasForeignKey(wi => wi.WordEntryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(wi => wi.WordEntryId)
                .IsUnique();
        });
    }
}


