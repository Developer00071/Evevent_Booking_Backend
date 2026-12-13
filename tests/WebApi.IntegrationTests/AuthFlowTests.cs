using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.DTOs.Auth;
using WebApi.IntegrationTests.Infrastructure;

namespace WebApi.IntegrationTests;

public class AuthFlowTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Register_ConfirmEmail_Login_ThenAccessProtectedEndpoint()
    {
        var client = CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.com";
        const string password = "Str0ng!Pass";

        // 1. Register
        var register = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto { FullName = "Integration User", Email = email, Password = password }, Ct);
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        // 2. Login is refused until the email is confirmed
        var early = await client.PostAsJsonAsync("/api/auth/login", new LoginDto { Email = email, Password = password }, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, early.StatusCode);

        // 3. Confirm with the token from the email
        var link = new Uri(Factory.Emails.LastTo(email, "confirm")!.Link!);
        var query = System.Web.HttpUtility.ParseQueryString(link.Query);
        var confirm = await client.PostAsJsonAsync("/api/auth/confirm-email",
            new ConfirmEmailDto { UserId = int.Parse(query["userId"]!), Token = query["token"]! }, Ct);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);

        // 4. Login and call a protected endpoint with the access token
        var login = await LoginAsync(client, email, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        var me = await client.GetAsync("/api/auth/me", Ct);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var current = (await ReadAsync<CurrentUserDto>(me)).Data!;
        Assert.Equal(email, current.Email);
        Assert.Equal("Attendee", current.Role);
        Assert.NotNull(current.AttendeeId);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401ProblemDetails()
    {
        var response = await CreateClient().GetAsync("/api/auth/me", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var response = await CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginDto { Email = "dave@example.com", Password = "Wrong!Pass1" }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_RotatesTheCookie_AndRejectsReuseOfTheOldOne()
    {
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginDto { Email = "eve@example.com", Password = DemoPassword }, Ct);
        var original = ReadRefreshCookie(login);
        Assert.NotNull(original);
        Assert.Contains(login.Headers.GetValues("Set-Cookie"), cookie => cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase));

        var refreshed = await SendRefreshAsync(client, original);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var rotated = ReadRefreshCookie(refreshed);
        Assert.NotNull(rotated);
        Assert.NotEqual(original, rotated);

        var reuse = await SendRefreshAsync(client, original);
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        // Reuse of a revoked token signs the user out everywhere: the rotated token is revoked too.
        var afterReuse = await SendRefreshAsync(client, rotated);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    private static Task<HttpResponseMessage> SendRefreshAsync(HttpClient client, string refreshToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", $"refresh_token={refreshToken}");
        return client.SendAsync(request, Ct);
    }
}
