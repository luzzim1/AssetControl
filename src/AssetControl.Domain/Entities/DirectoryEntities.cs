using AssetControl.Domain.Common;
using AssetControl.Domain.Exceptions;

namespace AssetControl.Domain.Entities;

public abstract class DirectoryEntry : Entity
{
    public string Name { get; private set; } = "";
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void Update(string name, string? description, bool isActive)
    {
        Name = Guard.Text(name, "Nome");
        Description = Guard.Optional(description);
        IsActive = isActive;
        Touch();
    }
}

public sealed class Category : DirectoryEntry
{
    private Category()
    {
    }

    public Category(string name, string? description = null) => Update(name, description, true);
}

public sealed class Department : DirectoryEntry
{
    private Department()
    {
    }

    public Department(string name, string? description = null) => Update(name, description, true);
}

public sealed class Employee : Entity
{
    private Employee()
    {
    }

    public Employee(
        string name,
        string email,
        string registration,
        string jobTitle,
        Guid departmentId)
        => Update(
            name,
            email,
            registration,
            jobTitle,
            departmentId,
            true);

    public string Name { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string Registration { get; private set; } = "";
    public string JobTitle { get; private set; } = "";

    public Guid DepartmentId { get; private set; }
    public Department Department { get; private set; } = null!;

    public bool IsActive { get; private set; } = true;

    public void Update(
        string name,
        string email,
        string registration,
        string jobTitle,
        Guid departmentId,
        bool active)
    {
        Name = Guard.Text(name, "Nome");
        Email = Guard.Text(email, "E-mail", 254).ToLowerInvariant();

        if (!System.Net.Mail.MailAddress.TryCreate(Email, out var parsed) || parsed.Address != Email)
            throw new BusinessException("E-mail inválido.");

        Registration = Guard.Text(registration, "Matrícula", 50).ToUpperInvariant();
        JobTitle = Guard.Text(jobTitle, "Cargo");
        DepartmentId = departmentId;
        IsActive = active;
        Touch();
    }
}
