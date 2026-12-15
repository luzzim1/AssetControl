using AssetControl.Domain.Entities;
using AssetControl.Domain.Enums;
using AssetControl.Domain.Exceptions;

namespace AssetControl.UnitTests;

public sealed class AssetRulesTests
{
    private readonly Department department = new("Tecnologia");
    private readonly Category category = new("Notebook");

    private Asset NewAsset() =>
        new(
            "Notebook",
            " pat-01 ",
            null,
            category.Id,
            department.Id,
            "Dell",
            "Latitude",
            DateOnly.FromDateTime(DateTime.UtcNow),
            1000m,
            null);

    private Employee NewEmployee() => new(
        "Pessoa",
        "pessoa@empresa.test",
        "001",
        "Analista",
        department.Id);

    [Fact]
    public void Normalizes_codes_and_keeps_optional_serial_null()
    {
        var asset = NewAsset();

        Assert.Equal("PAT-01", asset.Code);
        Assert.Null(asset.SerialNumber);
    }

    [Fact]
    public void Missing_acquisition_date_is_invalid_in_the_domain()
    {
        Assert.Throws<BusinessException>(() => new Asset(
            "Teste", "DATE-REQUIRED", null, category.Id, department.Id, "Teste", "Teste", default, 1, null));
    }

    [Fact]
    public void Assign_sets_in_use_and_records_actor()
    {
        var asset = NewAsset();
        var employee = NewEmployee();

        asset.Assign(employee, "actor", "Entrega inicial");

        Assert.Equal(AssetStatus.InUse, asset.Status);
        Assert.Single(asset.Assignments);
        Assert.Equal(employee.Id, asset.Assignments[0].EmployeeId);
        Assert.Equal("actor", asset.Movements.Single().ActorId);
    }

    [Fact]
    public void Cannot_assign_twice()
    {
        var asset = NewAsset();

        asset.Assign(NewEmployee(), "actor", null);

        Assert.Throws<ConflictException>(() => asset.Assign(NewEmployee(), "actor", null));
        Assert.Single(asset.Assignments);
    }

    [Fact]
    public void Cannot_assign_inactive_employee()
    {
        var asset = NewAsset();
        var employee = NewEmployee();

        employee.Update(
            employee.Name,
            employee.Email,
            employee.Registration,
            employee.JobTitle,
            department.Id,
            false);

        Assert.Throws<BusinessException>(() => asset.Assign(employee, "actor", null));
        Assert.Empty(asset.Assignments);
    }

    [Fact]
    public void Return_closes_assignment_without_erasing_history()
    {
        var asset = NewAsset();
        asset.Assign(NewEmployee(), "actor", null);

        asset.Return("actor", "Devolvido");

        Assert.Equal(AssetStatus.Available, asset.Status);
        Assert.NotNull(asset.Assignments.Single().ReturnedAt);
        Assert.Equal(2, asset.Movements.Count);

        asset.Assign(NewEmployee(), "actor", null);

        Assert.Equal(2, asset.Assignments.Count);
        Assert.Single(asset.Assignments, x => x.ReturnedAt == null);
    }

    [Fact]
    public void Return_without_assignment_fails() =>
        Assert.Throws<ConflictException>(() => NewAsset().Return("actor", null));

    [Fact]
    public void Maintenance_blocks_assignment_and_duplicate_maintenance()
    {
        var asset = NewAsset();

        asset.OpenMaintenance("Defeito", MaintenanceType.Corrective, "Técnico", "actor");

        Assert.Throws<ConflictException>(() => asset.Assign(NewEmployee(), "actor", null));
        Assert.Throws<ConflictException>(
            () => asset.OpenMaintenance("Outro", MaintenanceType.Preventive, "Técnico", "actor"));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Finishing_maintenance_restores_assignment_aware_status(bool assigned, bool cancel)
    {
        var asset = NewAsset();

        if (assigned)
            asset.Assign(NewEmployee(), "actor", null);

        var maintenance = asset.OpenMaintenance("Defeito", MaintenanceType.Corrective, "Técnico", "actor");

        asset.FinishMaintenance(
            maintenance,
            20m,
            DateTimeOffset.UtcNow,
            null,
            cancel);

        Assert.Equal(assigned ? AssetStatus.InUse : AssetStatus.Available, asset.Status);
        Assert.Equal(cancel ? MaintenanceStatus.Cancelled : MaintenanceStatus.Completed, maintenance.Status);
    }

    [Fact]
    public void Return_during_maintenance_keeps_maintenance_status()
    {
        var asset = NewAsset();

        asset.Assign(NewEmployee(), "actor", null);

        var maintenance = asset.OpenMaintenance("Defeito", MaintenanceType.Corrective, "Técnico", "actor");

        asset.Return("actor", null);

        Assert.Equal(AssetStatus.InMaintenance, asset.Status);

        asset.FinishMaintenance(
            maintenance,
            0,
            DateTimeOffset.UtcNow,
            null,
            false);

        Assert.Equal(AssetStatus.Available, asset.Status);
    }

    [Fact]
    public void Maintenance_cannot_finish_before_opening_or_with_negative_cost()
    {
        var asset = NewAsset();
        var maintenance = asset.OpenMaintenance("Defeito", MaintenanceType.Corrective, "Técnico", "actor");

        Assert.Throws<BusinessException>(() => asset.FinishMaintenance(
                maintenance,
                0,
                maintenance.CreatedAt.AddSeconds(-1),
                null,
                false));
        Assert.Throws<BusinessException>(() => asset.FinishMaintenance(
                maintenance,
                -1,
                DateTimeOffset.UtcNow,
                null,
                false));
        Assert.Equal(MaintenanceStatus.Open, maintenance.Status);
    }

    [Fact]
    public void Cannot_complete_maintenance_twice()
    {
        var asset = NewAsset();
        var m = asset.OpenMaintenance("Defeito", MaintenanceType.Corrective, "Técnico", "actor");

        asset.FinishMaintenance(
            m,
            0,
            DateTimeOffset.UtcNow,
            null,
            false);

        Assert.Throws<ConflictException>(() => asset.FinishMaintenance(
                m,
                0,
                DateTimeOffset.UtcNow,
                null,
                false));
    }

    [Fact]
    public void Retired_assets_cannot_move_or_enter_maintenance()
    {
        var asset = NewAsset();

        asset.Retire("actor", "Fim da vida útil");

        Assert.Throws<ConflictException>(() => asset.Assign(NewEmployee(), "actor", null));
        Assert.Throws<ConflictException>(() => asset.Transfer(new Department("Outro"), "actor", null));
        Assert.Throws<ConflictException>(
            () => asset.OpenMaintenance("Defeito", MaintenanceType.Corrective, "Técnico", "actor"));
        Assert.Single(asset.Movements);
        Assert.Equal(AssetStatus.Retired, asset.Status);
    }

    [Fact]
    public void Assigned_asset_cannot_be_retired()
    {
        var asset = NewAsset();

        asset.Assign(NewEmployee(), "actor", null);

        Assert.Throws<ConflictException>(() => asset.Retire("actor", null));
    }

    [Fact]
    public void Transfer_preserves_origin_and_rejects_inactive_destination()
    {
        var asset = NewAsset();
        var destination = new Department("Financeiro");

        asset.Transfer(destination, "actor", null);

        Assert.Equal(department.Id, asset.Movements.Single().FromDepartmentId);
        Assert.Equal(destination.Id, asset.DepartmentId);

        var inactive = new Department("Inativo");

        inactive.Update("Inativo", null, false);

        Assert.Throws<BusinessException>(() => asset.Transfer(inactive, "actor", null));
    }

    [Fact]
    public void Cannot_change_department_without_transfer()
    {
        var a = NewAsset();

        Assert.Throws<BusinessException>(() => a.Update(
                a.Name,
                a.Code,
                null,
                category.Id,
                Guid.NewGuid(),
                a.Manufacturer,
                a.Model,
                a.AcquiredOn,
                0,
                null));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Required_text_cannot_be_empty(string name)
    {
        Assert.Throws<BusinessException>(() => new Category(name));
        Assert.Throws<BusinessException>(() => new Department(name));
    }

    [Fact]
    public void Rejects_negative_acquisition_cost()
        => Assert.Throws<BusinessException>(() => new Asset(
                "A",
                "A",
                null,
                category.Id,
                department.Id,
                "M",
                "M",
                DateOnly.FromDateTime(DateTime.UtcNow),
                -1,
                null));

    [Fact]
    public void Rejects_invalid_email() =>
        Assert.Throws<BusinessException>(() => new Employee(
                "Pessoa",
                "inválido",
                "1",
                "Cargo",
                department.Id));
}
