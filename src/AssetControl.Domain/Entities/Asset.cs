using AssetControl.Domain.Common;
using AssetControl.Domain.Enums;
using AssetControl.Domain.Exceptions;

namespace AssetControl.Domain.Entities;

public sealed class Asset : Entity
{
    private Asset()
    {
    }

    public Asset(
        string name,
        string code,
        string? serial,
        Guid categoryId,
        Guid departmentId,
        string manufacturer,
        string model,
        DateOnly acquiredOn,
        decimal cost,
        string? description)
        => Update(
            name,
            code,
            serial,
            categoryId,
            departmentId,
            manufacturer,
            model,
            acquiredOn,
            cost,
            description);

    public string Name { get; private set; } = "";
    public string Code { get; private set; } = "";
    public string? SerialNumber { get; private set; }
    public string? Description { get; private set; }

    public string Manufacturer { get; private set; } = "";
    public string Model { get; private set; } = "";

    public DateOnly AcquiredOn { get; private set; }
    public decimal AcquisitionCost { get; private set; }

    public Guid CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    public Guid DepartmentId { get; private set; }
    public Department Department { get; private set; } = null!;

    public AssetStatus Status { get; private set; }

    public List<Assignment> Assignments { get; private set; } = [];
    public List<Maintenance> Maintenances { get; private set; } = [];
    public List<Movement> Movements { get; private set; } = [];

    public void Update(
        string name,
        string code,
        string? serial,
        Guid categoryId,
        Guid departmentId,
        string manufacturer,
        string model,
        DateOnly acquiredOn,
        decimal cost,
        string? description)
    {
        if (Status == AssetStatus.Retired)
            throw new BusinessException("Equipamento baixado não pode ser editado.");
        if (Id != Guid.Empty && DepartmentId != Guid.Empty && DepartmentId != departmentId)
            throw new BusinessException("Utilize uma transferência para alterar o departamento.");
        if (cost < 0 || cost > 9999999999999999.99m)
            throw new BusinessException("Valor de aquisição inválido.");
        if (acquiredOn == default)
            throw new BusinessException("Informe a data de aquisição.");
        if (acquiredOn > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new BusinessException("Aquisição não pode estar no futuro.");

        Name = Guard.Text(name, "Nome");
        Code = Guard.Text(code, "Patrimônio", 60).ToUpperInvariant();
        SerialNumber = Guard.Optional(serial, 100)?.ToUpperInvariant();
        CategoryId = categoryId;
        DepartmentId = departmentId;
        Manufacturer = Guard.Text(manufacturer, "Fabricante", 100);
        Model = Guard.Text(model, "Modelo", 100);
        AcquiredOn = acquiredOn;
        AcquisitionCost = cost;
        Description = Guard.Optional(description);
        Touch();
    }

    public void Assign(Employee employee, string actor, string? notes)
    {
        RequireMovable();

        if (Status != AssetStatus.Available || Assignments.Any(a => a.ReturnedAt == null))
            throw new ConflictException("Equipamento indisponível para entrega.");
        if (!employee.IsActive)
            throw new BusinessException("Colaborador inativo.");

        Assignments.Add(new Assignment(Id, employee.Id));
        Status = AssetStatus.InUse;
        Record(MovementType.Assignment, actor, notes, employee.Id);
    }

    public void Return(string actor, string? notes)
    {
        RequireMovable();

        var active = Assignments.SingleOrDefault(a => a.ReturnedAt == null)
            ?? throw new ConflictException("Não há uma associação ativa.");

        active.Close();

        if (Status != AssetStatus.InMaintenance)
            Status = AssetStatus.Available;

        Record(MovementType.Return, actor, notes, active.EmployeeId);
    }

    public void Transfer(Department destination, string actor, string? notes)
    {
        RequireMovable();

        if (!destination.IsActive)
            throw new BusinessException("Departamento inativo.");
        if (destination.Id == DepartmentId)
            throw new BusinessException("Selecione um departamento diferente.");

        var previous = DepartmentId;

        DepartmentId = destination.Id;
        Record(MovementType.Transfer, actor, notes, from: previous);
    }

    public Maintenance OpenMaintenance(
        string problem,
        MaintenanceType type,
        string technician,
        string actor)
    {
        RequireMovable();

        if (Maintenances.Any(m => m.Status == MaintenanceStatus.Open) || Status == AssetStatus.InMaintenance)
            throw new ConflictException("Já existe manutenção aberta.");

        var maintenance = new Maintenance(Id, problem, type, technician);

        Maintenances.Add(maintenance);
        Status = AssetStatus.InMaintenance;
        Touch();

        return maintenance;
    }

    public void FinishMaintenance(
        Maintenance maintenance,
        decimal cost,
        DateTimeOffset finishedAt,
        string? notes,
        bool cancel)
    {
        if (maintenance.AssetId != Id)
            throw new BusinessException("Manutenção de outro equipamento.");

        maintenance.Finish(cost, finishedAt, notes, cancel);
        Status = Assignments.Any(a => a.ReturnedAt == null) ? AssetStatus.InUse : AssetStatus.Available;
        Touch();
    }

    public void Retire(string actor, string? notes)
    {
        RequireMovable();

        if (Status != AssetStatus.Available)
            throw new ConflictException("Devolva o equipamento e encerre a manutenção antes da baixa.");

        Status = AssetStatus.Retired;
        Record(MovementType.Retirement, actor, notes);
    }

    private void RequireMovable()
    {
        if (Status == AssetStatus.Retired)
            throw new ConflictException("Equipamento baixado não pode ser movimentado.");
    }

    private void Record(
        MovementType type,
        string actor,
        string? notes,
        Guid? employee = null,
        Guid? from = null)
    {
        Movements.Add(new Movement(
                Id,
                type,
                actor,
                notes,
                employee,
                from,
                DepartmentId));

        Touch();
    }
}
