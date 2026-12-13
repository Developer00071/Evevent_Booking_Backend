using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Common;
using Application.DTOs.Auth;

namespace WebApi.IntegrationTests.Infrastructure;

[Collection(ApiCollection.Name)]
public abstract class ApiTestBase(ApiFactory factory)
{
    public const string DemoPassword = "Demo123!";

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected ApiFactory Factory => factory;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>A new HTTP client; the test is skipped when no PostgreSQL server is configured.</summary>
    protected HttpClient CreateClient()
    {
        Assert.SkipUnless(factory.IsAvailable, factory.UnavailableReason ?? string.Empty);
        return factory.CreateApiClient();
    }

    protected async Task<HttpClient> CreateClientAsync(string email, string password = DemoPassword)
    {
        var client = CreateClient();
        var login = await LoginAsync(client, email, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    protected static async Task<AuthResponseDto> LoginAsync(HttpClient client, string email, string password = DemoPassword)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginDto { Email = email, Password = password }, Ct);
        response.EnsureSuccessStatusCode();
        return (await ReadAsync<AuthResponseDto>(response)).Data!;
    }

    protected static async Task<Response<T>> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Response<T>>(Json, Ct))!;

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Json, Ct);

    /// <summary>Value of the refresh-token cookie from a Set-Cookie header, or null.</summary>
    protected static string? ReadRefreshCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.Select(cookie => cookie.Split(';')[0])
                .Where(pair => pair.StartsWith("refresh_token=", StringComparison.Ordinal))
                .Select(pair => pair["refresh_token=".Length..])
                .FirstOrDefault(value => value.Length > 0)
            : null;
}
