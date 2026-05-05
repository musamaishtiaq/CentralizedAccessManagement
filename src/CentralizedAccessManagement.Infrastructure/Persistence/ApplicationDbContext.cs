using CentralizedAccessManagement.Domain.Entities;
using CentralizedAccessManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CentralizedAccessManagement.Infrastructure.Persistence;

public sealed class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<ApplicationEntity> Applications => Set<ApplicationEntity>();

    public DbSet<PermissionEntity> Permissions => Set<PermissionEntity>();

    public DbSet<RefreshTokenEntity> RefreshTokens => Set<RefreshTokenEntity>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationEntity>(b =>
        {
            b.ToTable("Applications");
            b.HasKey(x => x.Id);
            b.Property(x => x.AppKey).IsRequired().HasMaxLength(64);
            b.Property(x => x.Audience).IsRequired().HasMaxLength(128);
            b.HasIndex(x => x.AppKey).IsUnique();
            b.HasIndex(x => x.Audience).IsUnique();
        });

        builder.Entity<PermissionEntity>(b =>
        {
            b.ToTable("Permissions");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(200);
            b.Property(x => x.Description).HasMaxLength(500);
            b.Property(x => x.Group).HasMaxLength(100);
            b.HasIndex(x => new { x.AppId, x.Name }).IsUnique();

            b.HasOne(x => x.App)
                .WithMany(x => x.Permissions)
                .HasForeignKey(x => x.AppId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RefreshTokenEntity>(b =>
        {
            b.ToTable("RefreshTokens");
            b.HasKey(x => x.Id);
            b.Property(x => x.Token).IsRequired().HasMaxLength(512);
            b.HasIndex(x => x.Token).IsUnique();
            b.HasIndex(x => new { x.UserId, x.AppId });
        });
    }
}

