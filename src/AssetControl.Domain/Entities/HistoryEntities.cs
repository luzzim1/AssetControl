using AssetControl.Domain.Common;
using AssetControl.Domain.Enums;
using AssetControl.Domain.Exceptions;

namespace AssetControl.Domain.Entities;

public sealed class Assignment : Entity
{
    private Assignment()
    {
    }

    public Assignment(Guid assetId, Guid employeeId)
    {
        AssetId = assetId;
        EmployeeId = employeeId;
    }

    public Guid AssetId { get; private set; }
    public Asset Asset { get; private set; } = null!;
    public Guid EmployeeId { get; private set; }
    public Employee Employee { get; private set; } = null!;
    public DateTimeOffset? ReturnedAt { get; private set; }

    public void Close()
    {
        if (ReturnedAt != null)
            throw new ConflictException("Associação já encerrada.");

        ReturnedAt = DateTimeOffset.UtcNow;
        Touch();
    }
}

public sealed class Maintenance : Entity
{
    private Maintenance()
    {
    }

    public Maintenance(
        Guid assetId,
        string problem,
        MaintenanceType type,
        string technician)
    {
        if (!Enum.IsDefined(type))
            throw new BusinessException("Tipo de manutenção inválido.");

        AssetId = assetId;
        Problem = Guard.Text(problem, "Problema", 2000);
        Type = type;
        Technician = Guard.Text(technician, "Técnico");
    }

    public Guid AssetId { get; private set; }
    public Asset Asset { get; private set; } = null!;
    public string Problem { get; private set; } = "";
    public string Technician { get; private set; } = "";
    public MaintenanceType Type { get; private set; }
    public MaintenanceStatus Status { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }
    public decimal Cost { get; private set; }
    public string? Notes { get; private set; }

    public void Finish(decimal cost, DateTimeOffset finishedAt, string? notes, bool cancel)
    {
        if (Status != MaintenanceStatus.Open)
            throw new ConflictException("Manutenção já encerrada.");
        if (cost < 0 || cost > 9999999999999999.99m)
            throw new BusinessException("Custo inválido.");
        if (finishedAt < CreatedAt || finishedAt > DateTimeOffset.UtcNow.AddMinutes(1))
            throw new BusinessException("Data de conclusão inválida.");

        Cost = cost;
        FinishedAt = finishedAt.ToUniversalTime();
        Notes = Guard.Optional(notes);
        Status = cancel ? MaintenanceStatus.Cancelled : MaintenanceStatus.Completed;
        Touch();
    }
}

public sealed class Movement
{
    private Movement()
    {
    }

    public Movement(
        Guid assetId,
        MovementType type,
        string actor,
        string? notes,
        Guid? employee,
        Guid? from,
        Guid to)
    {
        AssetId = assetId;
        Type = type;
        ActorId = actor;
        Notes = Guard.Optional(notes);
        EmployeeId = employee;
        FromDepartmentId = from;
        ToDepartmentId = to;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid AssetId { get; private set; }
    public Asset Asset { get; private set; } = null!;
    public MovementType Type { get; private set; }
    public string ActorId { get; private set; } = "";
    public string? Notes { get; private set; }
    public Guid? EmployeeId { get; private set; }
    public Guid? FromDepartmentId { get; private set; }
    public Guid ToDepartmentId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
}

public sealed class AuditLog
{
    private AuditLog()
    {
    }

    public AuditLog(
        string actor,
        string operation,
        string entity,
        string recordId)
    {
        ActorId = actor;
        Operation = operation;
        Entity = entity;
        RecordId = recordId;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string ActorId { get; private set; } = "";
    public string Operation { get; private set; } = "";
    public string Entity { get; private set; } = "";
    public string RecordId { get; private set; } = "";
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
}
