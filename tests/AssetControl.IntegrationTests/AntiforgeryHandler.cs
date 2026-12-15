using System.Net.Http.Json;
using AssetControl.API.Authentication;

namespace AssetControl.IntegrationTests;

public sealed class AntiforgeryHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.Method != HttpMethod.Get && request.Method != HttpMethod.Head && request.Method != HttpMethod.Options)
        {
            using var csrfRequest = new HttpRequestMessage(HttpMethod.Get, new Uri(request.RequestUri!, "/api/auth/csrf"));
            using var csrfResponse = await base.SendAsync(csrfRequest, ct);

            csrfResponse.EnsureSuccessStatusCode();

            var tokens = await csrfResponse.Content.ReadFromJsonAsync<CsrfResponse>(ct);

            request.Headers.Add(SessionCookie.AntiforgeryHeader, tokens!.RequestToken);
        }

        return await base.SendAsync(request, ct);
    }

    private sealed record CsrfResponse(string RequestToken);
}
