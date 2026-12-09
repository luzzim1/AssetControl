// Frozen shadow model from the EF-generated SQL; runtime entities are not reused.
#nullable enable
using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using AssetControl.Infrastructure.Persistence;
namespace AssetControl.Infrastructure.Persistence.Migrations;
public sealed partial class InitialCreate
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => BuildInitialModel(modelBuilder);

    internal static void BuildInitialModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.12").HasAnnotation("Relational:MaxIdentifierLength", 128);
        modelBuilder.UseIdentityColumns();
        modelBuilder.Entity("AssetControl.Domain.Entities.DirectoryEntry", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<string>("Name").IsRequired().HasMaxLength(160).HasColumnType("nvarchar(160)");
            b.Property<string>("Description").HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            b.Property<bool>("IsActive").HasColumnType("bit");
            b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
            b.Property<DateTimeOffset>("UpdatedAt").HasColumnType("datetimeoffset");
            b.Property<byte[]>("Version").IsRequired().IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().HasColumnType("rowversion");
            b.HasKey("Id");
            b.HasIndex("Name").IsUnique();
            b.UseTpcMappingStrategy();
            b.ToTable((string?)null);
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRole", b =>
        {
            b.Property<string>("Id").IsRequired().HasColumnType("nvarchar(450)");
            b.Property<string>("Name").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("NormalizedName").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("ConcurrencyStamp").IsConcurrencyToken().HasColumnType("nvarchar(max)");
            b.HasKey("Id");
            b.ToTable("AspNetRoles");
            b.HasIndex("NormalizedName").IsUnique().HasDatabaseName("RoleNameIndex").HasFilter("[NormalizedName] IS NOT NULL");
        });
        modelBuilder.Entity("AssetControl.Domain.Entities.AuditLog", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<string>("ActorId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<string>("Operation").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            b.Property<string>("Entity").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            b.Property<string>("RecordId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
            b.HasKey("Id");
            b.ToTable("AuditLogs");
            b.HasIndex("CreatedAt", "Id").HasDatabaseName("IX_AuditLogs_CreatedAt_Id");
        });
        modelBuilder.Entity("AssetControl.Domain.Entities.Category", b =>
        {
            b.HasBaseType("AssetControl.Domain.Entities.DirectoryEntry");
            b.ToTable("Categories");
        });
        modelBuilder.Entity("AssetControl.Domain.Entities.Department", b =>
        {
            b.HasBaseType("AssetControl.Domain.Entities.DirectoryEntry");
            b.ToTable("Departments");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().UseIdentityColumn().HasColumnType("int");
            b.Property<string>("RoleId").IsRequired().HasColumnType("nvarchar(450)");
            b.Property<string>("ClaimType").HasColumnType("nvarchar(max)");
            b.Property<string>("ClaimValue").HasColumnType("nvarchar(max)");
            b.HasKey("Id");
            b.ToTable("AspNetRoleClaims");
            b.HasIndex("RoleId").HasDatabaseName("IX_AspNetRoleClaims_RoleId");
        });
        modelBuilder.Entity("AssetControl.Domain.Entities.Asset", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<string>("Name").IsRequired().HasMaxLength(160).HasColumnType("nvarchar(160)");
            b.Property<string>("Code").IsRequired().HasMaxLength(60).HasColumnType("nvarchar(60)");
            b.Property<string>("SerialNumber").HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<string>("Description").HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            b.Property<string>("Manufacturer").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<string>("Model").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<DateOnly>("AcquiredOn").HasColumnType("date");
            b.Property<decimal>("AcquisitionCost").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            b.Property<Guid>("CategoryId").HasColumnType("uniqueidentifier");
            b.Property<Guid>("DepartmentId").HasColumnType("uniqueidentifier");
            b.Property<int>("Status").HasColumnType("int");
            b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
            b.Property<DateTimeOffset>("UpdatedAt").HasColumnType("datetimeoffset");
            b.Property<byte[]>("Version").IsRequired().IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().HasColumnType("rowversion");
            b.HasKey("Id");
            b.ToTable("Assets", t =>
            {
                t.HasCheckConstraint("CK_Assets_Cost", "[AcquisitionCost] >= 0");
                t.HasCheckConstraint("CK_Assets_Status", "[Status] IN (0,1,2,3)");
            });
            b.HasIndex("CategoryId").HasDatabaseName("IX_Assets_CategoryId");
            b.HasIndex("Code").IsUnique().HasDatabaseName("IX_Assets_Code");
            b.HasIndex("DepartmentId").HasDatabaseName("IX_Assets_DepartmentId");
            b.HasIndex("SerialNumber").IsUnique().HasDatabaseName("IX_Assets_SerialNumber").HasFilter("[SerialNumber] IS NOT NULL");
            b.HasIndex("Status", "CategoryId", "DepartmentId").HasDatabaseName("IX_Assets_Status_CategoryId_DepartmentId");
        });
        modelBuilder.Entity("AssetControl.Domain.Entities.Employee", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<string>("Name").IsRequired().HasMaxLength(160).HasColumnType("nvarchar(160)");
            b.Property<string>("Email").IsRequired().HasMaxLength(254).HasColumnType("nvarchar(254)");
            b.Property<string>("Registration").IsRequired().HasMaxLength(50).HasColumnType("nvarchar(50)");
            b.Property<string>("JobTitle").IsRequired().HasMaxLength(160).HasColumnType("nvarchar(160)");
            b.Property<Guid>("DepartmentId").HasColumnType("uniqueidentifier");
            b.Property<bool>("IsActive").HasColumnType("bit");
            b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
            b.Property<DateTimeOffset>("UpdatedAt").HasColumnType("datetimeoffset");
            b.Property<byte[]>("Version").IsRequired().IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().HasColumnType("rowversion");
            b.HasKey("Id");
            b.ToTable("Employees");
            b.HasIndex("DepartmentId").HasDatabaseName("IX_Employees_DepartmentId");
            b.HasIndex("Email").IsUnique().HasDatabaseName("IX_Employees_Email");
            b.HasIndex("Registration").IsUnique().HasDatabaseName("IX_Employees_Registration");
        });
        modelBuilder.Entity("AssetControl.Domain.Entities.Maintenance", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("AssetId").HasColumnType("uniqueidentifier");
            b.Property<string>("Problem").IsRequired().HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            b.Property<string>("Technician").IsRequired().HasMaxLength(160).HasColumnType("nvarchar(160)");
            b.Property<int>("Type").HasColumnType("int");
            b.Property<int>("Status").HasColumnType("int");
            b.Property<DateTimeOffset?>("FinishedAt").HasColumnType("datetimeoffset");
            b.Property<decimal>("Cost").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            b.Property<string>("Notes").HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
            b.Property<DateTimeOffset>("UpdatedAt").HasColumnType("datetimeoffset");
            b.Property<byte[]>("Version").IsRequired().IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().HasColumnType("rowversion");
            b.HasKey("Id");
            b.ToTable("Maintenances", t =>
            {
                t.HasCheckConstraint("CK_Maintenances_Cost", "[Cost] >= 0");
                t.HasCheckConstraint("CK_Maintenances_Dates", "([Status] = 0 AND [FinishedAt] IS NULL) OR ([Status] IN (1,2) AND [FinishedAt] IS NOT NULL AND [FinishedAt] >= [CreatedAt])");
                t.HasCheckConstraint("CK_Maintenances_Type", "[Type] IN (0,1)");
            });
            b.HasIndex("AssetId").IsUnique().HasDatabaseName("IX_Maintenances_AssetId").HasFilter("[Status] = 0");
        });
        modelBuilder.Entity("AssetControl.Infrastructure.Identity.ApplicationUser", b =>
        {
            b.Property<string>("Id").IsRequired().HasColumnType("nvarchar(450)");
            b.Property<string>("Name").IsRequired().HasMaxLength(160).HasColumnType("nvarchar(160)");
            b.Property<bool>("IsActive").HasColumnType("bit");
            b.Property<Guid?>("EmployeeId").HasColumnType("uniqueidentifier");
            b.Property<string>("UserName").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("NormalizedUserName").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("Email").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<string>("NormalizedEmail").HasMaxLength(256).HasColumnType("nvarchar(256)");
            b.Property<bool>("EmailConfirmed").HasColumnType("bit");
            b.Property<string>("PasswordHash").HasColumnType("nvarchar(max)");
            b.Property<string>("SecurityStamp").HasColumnType("nvarchar(max)");
            b.Property<string>("ConcurrencyStamp").IsConcurrencyToken().HasColumnType("nvarchar(max)");
            b.Property<string>("PhoneNumber").HasColumnType("nvarchar(max)");
            b.Property<bool>("PhoneNumberConfirmed").HasColumnType("bit");
            b.Property<bool>("TwoFactorEnabled").HasColumnType("bit");
            b.Property<DateTimeOffset?>("LockoutEnd").HasColumnType("datetimeoffset");
            b.Property<bool>("LockoutEnabled").HasColumnType("bit");
            b.Property<int>("AccessFailedCount").HasColumnType("int");
            b.HasKey("Id");
            b.ToTable("AspNetUsers");
            b.HasIndex("NormalizedEmail").HasDatabaseName("EmailIndex");
            b.HasIndex("Email").IsUnique().HasDatabaseName("IX_AspNetUsers_Email").HasFilter("[Email] IS NOT NULL");
            b.HasIndex("EmployeeId").IsUnique().HasDatabaseName("IX_AspNetUsers_EmployeeId").HasFilter("[EmployeeId] IS NOT NULL");
            b.HasIndex("NormalizedUserName").IsUnique().HasDatabaseName("UserNameIndex").HasFilter("[NormalizedUserName] IS NOT NULL");
        });
        modelBuilder.Entity("AssetControl.Domain.Entities.Assignment", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("AssetId").HasColumnType("uniqueidentifier");
            b.Property<Guid>("EmployeeId").HasColumnType("uniqueidentifier");
            b.Property<DateTimeOffset?>("ReturnedAt").HasColumnType("datetimeoffset");
            b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
            b.Property<DateTimeOffset>("UpdatedAt").HasColumnType("datetimeoffset");
            b.Property<byte[]>("Version").IsRequired().IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().HasColumnType("rowversion");
            b.HasKey("Id");
            b.ToTable("Assignments", t =>
            {
                t.HasCheckConstraint("CK_Assignments_Dates", "[ReturnedAt] IS NULL OR [ReturnedAt] >= [CreatedAt]");
            });
            b.HasIndex("AssetId").IsUnique().HasDatabaseName("IX_Assignments_AssetId").HasFilter("[ReturnedAt] IS NULL");
            b.HasIndex("EmployeeId").HasDatabaseName("IX_Assignments_EmployeeId");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<string>", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().UseIdentityColumn().HasColumnType("int");
            b.Property<string>("UserId").IsRequired().HasColumnType("nvarchar(450)");
            b.Property<string>("ClaimType").HasColumnType("nvarchar(max)");
            b.Property<string>("ClaimValue").HasColumnType("nvarchar(max)");
            b.HasKey("Id");
            b.ToTable("AspNetUserClaims");
            b.HasIndex("UserId").HasDatabaseName("IX_AspNetUserClaims_UserId");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<string>", b =>
        {
            b.Property<string>("LoginProvider").IsRequired().HasColumnType("nvarchar(450)");
            b.Property<string>("ProviderKey").IsRequired().HasColumnType("nvarchar(450)");
            b.Property<string>("ProviderDisplayName").HasColumnType("nvarchar(max)");
            b.Property<string>("UserId").IsRequired().HasColumnType("nvarchar(450)");
            b.HasKey("LoginProvider", "ProviderKey");
            b.ToTable("AspNetUserLogins");
            b.HasIndex("UserId").HasDatabaseName("IX_AspNetUserLogins_UserId");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<string>", b =>
        {
            b.Property<string>("UserId").IsRequired().HasColumnType("nvarchar(450)");
            b.Property<string>("RoleId").IsRequired().HasColumnType("nvarchar(450)");
            b.HasKey("UserId", "RoleId");
            b.ToTable("AspNetUserRoles");
            b.HasIndex("RoleId").HasDatabaseName("IX_AspNetUserRoles_RoleId");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<string>", b =>
        {
            b.Property<string>("UserId").IsRequired().HasColumnType("nvarchar(450)");
            b.Property<string>("LoginProvider").IsRequired().HasColumnType("nvarchar(450)");
            b.Property<string>("Name").IsRequired().HasColumnType("nvarchar(450)");
            b.Property<string>("Value").HasColumnType("nvarchar(max)");
            b.HasKey("UserId", "LoginProvider", "Name");
            b.ToTable("AspNetUserTokens");
        });
        modelBuilder.Entity("AssetControl.Domain.Entities.Movement", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            b.Property<Guid>("AssetId").HasColumnType("uniqueidentifier");
            b.Property<int>("Type").HasColumnType("int");
            b.Property<string>("ActorId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            b.Property<string>("Notes").HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            b.Property<Guid?>("EmployeeId").HasColumnType("uniqueidentifier");
            b.Property<Guid?>("FromDepartmentId").HasColumnType("uniqueidentifier");
            b.Property<Guid>("ToDepartmentId").HasColumnType("uniqueidentifier");
            b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
            b.HasKey("Id");
            b.ToTable("Movements");
            b.HasIndex("ActorId").HasDatabaseName("IX_Movements_ActorId");
            b.HasIndex("AssetId").HasDatabaseName("IX_Movements_AssetId");
            b.HasIndex("CreatedAt", "Id").HasDatabaseName("IX_Movements_CreatedAt_Id");
            b.HasIndex("EmployeeId").HasDatabaseName("IX_Movements_EmployeeId");
            b.HasIndex("FromDepartmentId").HasDatabaseName("IX_Movements_FromDepartmentId");
            b.HasIndex("ToDepartmentId").HasDatabaseName("IX_Movements_ToDepartmentId");
        });
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>", b => b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole", null).WithMany().HasForeignKey("RoleId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_AspNetRoleClaims_AspNetRoles_RoleId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Asset", b => b.HasOne("AssetControl.Domain.Entities.Category", null).WithMany().HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Assets_Categories_CategoryId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Asset", b => b.HasOne("AssetControl.Domain.Entities.Department", null).WithMany().HasForeignKey("DepartmentId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Assets_Departments_DepartmentId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Employee", b => b.HasOne("AssetControl.Domain.Entities.Department", null).WithMany().HasForeignKey("DepartmentId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Employees_Departments_DepartmentId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Maintenance", b => b.HasOne("AssetControl.Domain.Entities.Asset", null).WithMany().HasForeignKey("AssetId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Maintenances_Assets_AssetId"));
        modelBuilder.Entity("AssetControl.Infrastructure.Identity.ApplicationUser", b => b.HasOne("AssetControl.Domain.Entities.Employee", null).WithMany().HasForeignKey("EmployeeId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_AspNetUsers_Employees_EmployeeId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Assignment", b => b.HasOne("AssetControl.Domain.Entities.Asset", null).WithMany().HasForeignKey("AssetId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Assignments_Assets_AssetId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Assignment", b => b.HasOne("AssetControl.Domain.Entities.Employee", null).WithMany().HasForeignKey("EmployeeId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Assignments_Employees_EmployeeId"));
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<string>", b => b.HasOne("AssetControl.Infrastructure.Identity.ApplicationUser", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_AspNetUserClaims_AspNetUsers_UserId"));
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<string>", b => b.HasOne("AssetControl.Infrastructure.Identity.ApplicationUser", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_AspNetUserLogins_AspNetUsers_UserId"));
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<string>", b => b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole", null).WithMany().HasForeignKey("RoleId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_AspNetUserRoles_AspNetRoles_RoleId"));
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<string>", b => b.HasOne("AssetControl.Infrastructure.Identity.ApplicationUser", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_AspNetUserRoles_AspNetUsers_UserId"));
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<string>", b => b.HasOne("AssetControl.Infrastructure.Identity.ApplicationUser", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_AspNetUserTokens_AspNetUsers_UserId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Movement", b => b.HasOne("AssetControl.Infrastructure.Identity.ApplicationUser", null).WithMany().HasForeignKey("ActorId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Movements_AspNetUsers_ActorId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Movement", b => b.HasOne("AssetControl.Domain.Entities.Asset", null).WithMany().HasForeignKey("AssetId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Movements_Assets_AssetId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Movement", b => b.HasOne("AssetControl.Domain.Entities.Department", null).WithMany().HasForeignKey("FromDepartmentId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Movements_Departments_FromDepartmentId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Movement", b => b.HasOne("AssetControl.Domain.Entities.Department", null).WithMany().HasForeignKey("ToDepartmentId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Movements_Departments_ToDepartmentId"));
        modelBuilder.Entity("AssetControl.Domain.Entities.Movement", b => b.HasOne("AssetControl.Domain.Entities.Employee", null).WithMany().HasForeignKey("EmployeeId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Movements_Employees_EmployeeId"));
    }
}
