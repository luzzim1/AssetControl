namespace AssetControl.Infrastructure.Authentication;

public sealed class JwtSettings
{
    public string Issuer { get; set; } = "AssetControl";
    public string Audience { get; set; } = "AssetControl.Web";
    public string SigningKey { get; set; } = "";

    public const int LifetimeMinutes = 15;
}
