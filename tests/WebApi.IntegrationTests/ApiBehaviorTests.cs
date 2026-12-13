using System.Net;
using System.Net.Http.Json;
using Application.DTOs.Auth;
using WebApi.IntegrationTests.Infrastructure;

namespace WebApi.IntegrationTests;

public class ApiBehaviorTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Health_ReportsHealthyDatabase()
    {
        var response = await CreateClient().GetAsync("/health", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("Healthy", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task InvalidInput_Returns400WithErrorsPerField()
    {
        var response = await CreateClient().PostAsJsonAsync("/api/auth/register",
            new RegisterDto { FullName = "", Email = "not-an-email", Password = "weak" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("FullName", out _));
        Assert.True(errors.TryGetProperty("Email", out _));
        Assert.True(errors.TryGetProperty("Password", out _));
    }

    [Fact]
    public async Task UnknownResource_Returns404ProblemDetails_WithTraceId()
    {
        var response = await CreateClient().GetAsync("/api/events/999999", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(404, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("traceId", out _));
        Assert.False(body.TryGetProperty("stackTrace", out _));
    }

    [Fact]
    public async Task Responses_IncludeSecurityHeaders()
    {
        var response = await CreateClient().GetAsync("/api/categories", Ct);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
    }
}
