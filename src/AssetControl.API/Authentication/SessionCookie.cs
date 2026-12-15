namespace AssetControl.API.Authentication;

public static class SessionCookie
{
    public const string Name = "__Host-AssetControl.Session";
    public const string AntiforgeryName = "__Host-AssetControl.Antiforgery";
    public const string AntiforgeryHeader = "X-CSRF-TOKEN";

    public static void Write(HttpResponse response, string token, DateTimeOffset expiresAt) =>
        response.Cookies.Append(Name, token, Options(expiresAt));

    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name, Options());

    private static CookieOptions Options(DateTimeOffset? expiresAt = null) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true,
        Expires = expiresAt
    };
}
