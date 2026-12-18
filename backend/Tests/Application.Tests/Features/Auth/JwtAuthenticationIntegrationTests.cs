
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using API.Extensions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Application.Tests.Features.Auth;

public class JwtAuthenticationIntegrationTests
{
    private const string TestSecret =
        "TestSecretKeyForJwtAuthentication123456789";

    private const string InvalidSecret =
        "AnotherSecretKeyForJwtAuthentication123456";

    private const string TestIssuer = "SmartAIDashboard.Tests";
    private const string TestAudience = "SmartAIDashboard.Tests.Client";

    private static TestServer CreateServer()
    {
        var configuration = new Dictionary<string, string?>
        {
            ["JwtSettings:Secret"] = TestSecret,
            ["JwtSettings:Issuer"] = TestIssuer,
            ["JwtSettings:Audience"] = TestAudience,
            ["JwtSettings:ExpiryMinutes"] = "30"
        };

        var builder = new WebHostBuilder()
            .ConfigureAppConfiguration(config =>
                config.AddInMemoryCollection(configuration))
            .ConfigureServices((context, services) =>
            {
                services.AddRouting();
                services.AddAuth(context.Configuration);
            })
            .Configure(app =>
            {
                app.UseRouting();
                app.UseAuthentication();
                app.UseAuthorization();

                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapGet(
                            "/protected",
                            async context =>
                            {
                                await context.Response.WriteAsync("Authorized");
                            })
                        .RequireAuthorization();
                });
            });

        return new TestServer(builder);
    }

    private static string GenerateToken(
    string? secret = null,
    DateTime? expiry = null)
    {
        var now = DateTime.UtcNow;

        var signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(secret ?? TestSecret));

        var credentials = new SigningCredentials(
            signingKey,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: TestIssuer,
            audience: TestAudience,
            claims: new[]
            {
            new Claim(ClaimTypes.NameIdentifier, "test-user")
            },
            notBefore: now.AddMinutes(-20),
            expires: expiry ?? now.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task ValidToken_Returns200()
    {
        using var server = CreateServer();
        using var client = server.CreateClient();

        var token = GenerateToken();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                token);

        var response = await client.GetAsync("/protected");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal("Authorized", body);
    }

    [Fact]
    public async Task ExpiredToken_Returns401()
    {
        using var server = CreateServer();
        using var client = server.CreateClient();

        var token = GenerateToken(
            expiry: DateTime.UtcNow.AddMinutes(-10));

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                token);

        var response = await client.GetAsync("/protected");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MalformedToken_Returns401()
    {
        using var server = CreateServer();
        using var client = server.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                "this-is-not-a-valid-jwt");

        var response = await client.GetAsync("/protected");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InvalidSigningKey_Returns401()
    {
        using var server = CreateServer();
        using var client = server.CreateClient();

        var token = GenerateToken(secret: InvalidSecret);

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                token);

        var response = await client.GetAsync("/protected");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MissingToken_Returns401()
    {
        using var server = CreateServer();
        using var client = server.CreateClient();

        var response = await client.GetAsync("/protected");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
