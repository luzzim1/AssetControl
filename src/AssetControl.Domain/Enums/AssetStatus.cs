namespace AssetControl.Domain.Enums;

public enum AssetStatus
{
    Available, InUse, InMaintenance, Retired
}

public enum MaintenanceStatus
{
    Open, Completed, Cancelled
}

public enum MaintenanceType
{
    Corrective, Preventive
}

public enum MovementType
{
    Assignment, Return, Transfer, Retirement
}
