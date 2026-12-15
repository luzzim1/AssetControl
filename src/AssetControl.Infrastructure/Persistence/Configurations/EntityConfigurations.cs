using AssetControl.Domain.Common;
using AssetControl.Domain.Entities;
using AssetControl.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetControl.Infrastructure.Persistence.Configurations;

internal static class Mapping
{
    public static void Base<T>(EntityTypeBuilder<T> b) where T : Entity
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Version).IsRowVersion();
    }
}

public sealed class DirectoryConfiguration : IEntityTypeConfiguration<DirectoryEntry>
{
    public void Configure(EntityTypeBuilder<DirectoryEntry> b)
    {
        Mapping.Base(b);
        b.UseTpcMappingStrategy();

        b.Property(x => x.Name).HasMaxLength(160).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000);

        b.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b) => b.ToTable("Categories");
}

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b) => b.ToTable("Departments");
}

public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> b)
    {
        Mapping.Base(b);

        b.Property(x => x.Name).HasMaxLength(160);
        b.Property(x => x.Email).HasMaxLength(254);
        b.Property(x => x.Registration).HasMaxLength(50);
        b.Property(x => x.JobTitle).HasMaxLength(160);

        b.HasIndex(x => x.Email).IsUnique();
        b.HasIndex(x => x.Registration).IsUnique();

        b.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId);
    }
}

public sealed class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> b)
    {
        Mapping.Base(b);
        b.ToTable(
            "Assets",
            t =>
            {
                t.HasCheckConstraint("CK_Assets_Cost", "[AcquisitionCost] >= 0");
                t.HasCheckConstraint("CK_Assets_Status", "[Status] IN (0,1,2,3)");
            });

        b.Property(x => x.Name).HasMaxLength(160);
        b.Property(x => x.Code).HasMaxLength(60);
        b.Property(x => x.SerialNumber).HasMaxLength(100);
        b.Property(x => x.Manufacturer).HasMaxLength(100);
        b.Property(x => x.Model).HasMaxLength(100);
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.AcquisitionCost).HasPrecision(18, 2);

        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => x.SerialNumber).IsUnique().HasFilter("[SerialNumber] IS NOT NULL");
        b.HasIndex(x => new { x.Status, x.CategoryId, x.DepartmentId });

        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        b.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId);
    }
}

public sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> b)
    {
        Mapping.Base(b);

        b.HasOne(x => x.Asset).WithMany(x => x.Assignments).HasForeignKey(x => x.AssetId);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId);

        b.HasIndex(x => x.AssetId).IsUnique().HasFilter("[ReturnedAt] IS NULL");

        b.ToTable(
            "Assignments",
            t => t.HasCheckConstraint("CK_Assignments_Dates", "[ReturnedAt] IS NULL OR [ReturnedAt] >= [CreatedAt]"));
    }
}

public sealed class MaintenanceConfiguration : IEntityTypeConfiguration<Maintenance>
{
    public void Configure(EntityTypeBuilder<Maintenance> b)
    {
        Mapping.Base(b);

        b.HasOne(x => x.Asset).WithMany(x => x.Maintenances).HasForeignKey(x => x.AssetId);

        b.Property(x => x.Problem).HasMaxLength(2000);
        b.Property(x => x.Technician).HasMaxLength(160);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.Cost).HasPrecision(18, 2);

        b.HasIndex(x => x.AssetId).IsUnique().HasFilter("[Status] = 0");

        b.ToTable(
            "Maintenances",
            t =>
            {
                t.HasCheckConstraint("CK_Maintenances_Cost", "[Cost] >= 0");
                t.HasCheckConstraint(
                    "CK_Maintenances_Dates",
                    "([Status] = 0 AND [FinishedAt] IS NULL) OR ([Status] IN (1,2) AND [FinishedAt] IS NOT NULL AND [FinishedAt] >= [CreatedAt])");
                t.HasCheckConstraint("CK_Maintenances_Type", "[Type] IN (0,1)");
            });
    }
}

public sealed class MovementConfiguration : IEntityTypeConfiguration<Movement>
{
    public void Configure(EntityTypeBuilder<Movement> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.ActorId).HasMaxLength(450);
        b.HasOne(x => x.Asset).WithMany(x => x.Movements).HasForeignKey(x => x.AssetId);
        b.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId);
        b.HasOne<Department>().WithMany().HasForeignKey(x => x.FromDepartmentId);
        b.HasOne<Department>().WithMany().HasForeignKey(x => x.ToDepartmentId);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorId);
        b.HasIndex(x => new { x.CreatedAt, x.Id });
    }
}

public sealed class AuditConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ActorId).HasMaxLength(450);
        b.Property(x => x.Operation).HasMaxLength(80);
        b.Property(x => x.Entity).HasMaxLength(80);
        b.Property(x => x.RecordId).HasMaxLength(450);
        b.HasIndex(x => new { x.CreatedAt, x.Id });
    }
}

public sealed class UserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> b)
    {
        b.Property(x => x.Name).HasMaxLength(160);
        b.HasIndex(x => x.Email).IsUnique();
        b.HasIndex(x => x.EmployeeId).IsUnique().HasFilter("[EmployeeId] IS NOT NULL");
        b.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId);
    }
}
