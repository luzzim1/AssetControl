namespace AssetControl.Domain.Common;

public abstract class Entity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; protected set; } = DateTimeOffset.UtcNow;
    public byte[] Version { get; private set; } = [];

    protected void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}

public static class Guard
{
    public static string Text(string? value, string field, int max = 160)
    {
        var text = value?.Trim();

        if (string.IsNullOrWhiteSpace(text) || text.Length > max)
            throw new Exceptions.BusinessException($"{field}: informe entre 1 e {max} caracteres.");

        return text;
    }

    public static string? Optional(string? value, int max = 2000)
    {
        if (value?.Length > max)
            throw new Exceptions.BusinessException($"Texto excede {max} caracteres.");

        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
