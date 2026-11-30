using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Web.Domain;

namespace MpftClinicSpace.Web.Data;

public class ClinicSpaceDbContext(DbContextOptions<ClinicSpaceDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Region> Regions => Set<Region>();

    public DbSet<Site> Sites => Set<Site>();

    public DbSet<Building> Buildings => Set<Building>();

    public DbSet<ClinicalSpaceRequest> ClinicalSpaceRequests => Set<ClinicalSpaceRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        //*
        //Use the Fluent API in OnModelCreating rather than data-annotation attributes on the
        //entities.That keeps the domain classes free of persistence concerns, and puts all the
        //database decisions in one file.

        //Each file has one job. To understand the workflow, read the entity.
        //To understand the database design, read the DbContext. This is the single responsibility principle.

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.Property(u => u.Username).HasMaxLength(100).IsRequired();
            entity.HasIndex(u => u.Username).IsUnique();
            entity.Property(u => u.DisplayName).HasMaxLength(350).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(254).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Region>(entity =>
        {
            entity.ToTable("Regions");
            entity.Property(r => r.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(r => r.Name).IsUnique();
        });

        modelBuilder.Entity<Site>(entity =>
        {
            entity.ToTable("Sites");
            entity.Property(s => s.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(s => new { s.RegionId, s.Name }).IsUnique();
            entity.HasOne(s => s.Region)
                .WithMany(r => r.Sites)
                .HasForeignKey(s => s.RegionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Building>(entity =>
        {
            entity.ToTable("Buildings");
            entity.Property(b => b.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(b => new { b.SiteId, b.Name }).IsUnique();
            entity.HasOne(b => b.Site)
                .WithMany(s => s.Buildings)
                .HasForeignKey(b => b.SiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ClinicalSpaceRequest>(entity =>
        {
            entity.ToTable("ClinicalSpaceRequests", table =>
                table.HasCheckConstraint("CK_ClinicalSpaceRequests_EndAfterStart", "[EndDateTime] > [StartDateTime]"));

            entity.Property(r => r.CostCode).HasMaxLength(20).IsRequired();
            entity.Property(r => r.BudgetHolderName).HasMaxLength(100).IsRequired();
            entity.Property(r => r.BudgetHolderEmail).HasMaxLength(254).IsRequired();
            entity.Property(r => r.AdditionalRequirements).HasMaxLength(1000);
            entity.Property(r => r.DecisionReason).HasMaxLength(1000);
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(r => r.ConcurrencyStamp).IsConcurrencyToken();

            // Restrict deletes: requests are an audit record and must not disappear
            // because a user or a location was removed.
            entity.HasOne(r => r.Requester)
                .WithMany(u => u.Requests)
                .HasForeignKey(r => r.RequesterId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.DecidedBy)
                .WithMany()
                .HasForeignKey(r => r.DecidedById)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Building)
                .WithMany()
                .HasForeignKey(r => r.BuildingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => r.RequesterId);
            entity.HasIndex(r => r.Status);
            entity.HasIndex(r => r.CreatedAtUtc);
        });
    }
}
