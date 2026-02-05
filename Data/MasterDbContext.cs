using Microsoft.EntityFrameworkCore;
using OpenskyHRM.Models;

namespace OpenskyHRM.Data;

/// <summary>
/// Database context for the Master database (shared by all tenants)
/// </summary>
public class MasterDbContext : DbContext
{
    public MasterDbContext(DbContextOptions<MasterDbContext> options) : base(options)
    {
    }

    public DbSet<Company> Companies { get; set; }
    public DbSet<UserCompanyMapping> UserCompanyMappings { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Set default schema for all entities
        modelBuilder.HasDefaultSchema("Administrator");

        modelBuilder.Entity<Company>(entity =>
        {
            entity.ToTable("Companies", "Administrator");
            entity.HasKey(e => e.CompanyId);
            entity.HasIndex(e => e.BusinessEmail).IsUnique();
            entity.HasIndex(e => e.CompanyDatabaseName).IsUnique();
            entity.HasIndex(e => e.Username).IsUnique();
        });

        modelBuilder.Entity<UserCompanyMapping>(entity =>
        {
            entity.ToTable("UserCompanyMappings", "Administrator");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email);
            entity.HasIndex(e => e.Username);
            entity.HasOne(e => e.Company)
                  .WithMany()
                  .HasForeignKey(e => e.CompanyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
