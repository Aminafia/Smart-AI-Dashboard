
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using API.Extensions;
using Core.Constants;
using Core.Entities;
using Infrastructure.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace SmartAIDashboard.Application.Tests.Auth;

public sealed class JwtConfigurationValidationTests
{
    private const string ValidSecret = "0123456789ABCDEF0123456789ABCDEF";
    private const string ValidIssuer = "SmartAIDashboard";
    private const string ValidAudience = "SmartAIDashboardUsers";
    private const int ValidExpiryMinutes = 60;

    private static IConfiguration BuildConfiguration(Dictionary<string, string?>? values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values ?? new Dictionary<string, string?>())
            .Build();
    }

    private static Dictionary<string, string?> CreateValidConfigDictionary() => new()
    {
        [$"{JwtSettings.SectionName}:Secret"] = ValidSecret,
        [$"{JwtSettings.SectionName}:Issuer"] = ValidIssuer,
        [$"{JwtSettings.SectionName}:Audience"] = ValidAudience,
        [$"{JwtSettings.SectionName}:ExpiryMinutes"] =
            ValidExpiryMinutes.ToString()
    };

    [Fact]
    public void Validate_ValidConfiguration_ReturnsSuccess()
    {
        var config = BuildConfiguration(CreateValidConfigDictionary());

        var validator = new JwtSettingsValidator(config);

        var settings = config
            .GetSection(JwtSettings.SectionName)
            .Get<JwtSettings>()!;

        var result = validator.Validate(Options.DefaultName, settings);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_MissingJwtSection_FailsWithClearError()
    {
        var config = BuildConfiguration(new Dictionary<string, string?>());

        var validator = new JwtSettingsValidator(config);

        var result = validator.Validate(Options.DefaultName, new JwtSettings());

        Assert.True(result.Failed);
        Assert.Contains(JwtSettings.SectionName, result.FailureMessage);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_EmptyOrWhitespaceSecret_FailsWithoutExposingValue(string invalidSecret)
    {
        var dict = CreateValidConfigDictionary();

        dict[$"{JwtSettings.SectionName}:Secret"] = invalidSecret;

        var config = BuildConfiguration(dict);
        var validator = new JwtSettingsValidator(config);
        var settings = config
            .GetSection(JwtSettings.SectionName)
            .Get<JwtSettings>()!;

        var result = validator.Validate(Options.DefaultName, settings);

        Assert.True(result.Failed);
        Assert.Contains("Secret", result.FailureMessage);
    }

    [Fact]
    public void Validate_SecretShorterThan32Utf8Bytes_FailsWithoutExposingSecret()
    {
        const string shortSecret = "short-secret-under-32-bytes";

        var dict = CreateValidConfigDictionary();

        dict[$"{JwtSettings.SectionName}:Secret"] = shortSecret;

        var config = BuildConfiguration(dict);
        var validator = new JwtSettingsValidator(config);

        var settings = config
            .GetSection(JwtSettings.SectionName)
            .Get<JwtSettings>()!;

        var result = validator.Validate(Options.DefaultName, settings);

        Assert.True(result.Failed);
        Assert.DoesNotContain(shortSecret, result.FailureMessage);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_MissingOrWhitespaceIssuer_Fails(string invalidIssuer)
    {
        var dict = CreateValidConfigDictionary();

        dict[$"{JwtSettings.SectionName}:Issuer"] = invalidIssuer;

        var config = BuildConfiguration(dict);
        var validator = new JwtSettingsValidator(config);

        var settings = config
            .GetSection(JwtSettings.SectionName)
            .Get<JwtSettings>()!;

        var result = validator.Validate(Options.DefaultName, settings);

        Assert.True(result.Failed);
        Assert.Contains("Issuer", result.FailureMessage);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_MissingOrWhitespaceAudience_Fails(string invalidAudience)
    {
        var dict = CreateValidConfigDictionary();

        dict[$"{JwtSettings.SectionName}:Audience"] = invalidAudience;

        var config = BuildConfiguration(dict);
        var validator = new JwtSettingsValidator(config);

        var settings = config
            .GetSection(JwtSettings.SectionName)
            .Get<JwtSettings>()!;

        var result = validator.Validate(Options.DefaultName, settings);

        Assert.True(result.Failed);
        Assert.Contains("Audience", result.FailureMessage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-15)]
    public void Validate_ZeroOrNegativeExpiry_Fails(int invalidExpiry)
    {
        var dict = CreateValidConfigDictionary();

        dict[$"{JwtSettings.SectionName}:ExpiryMinutes"] =
            invalidExpiry.ToString();

        var config = BuildConfiguration(dict);
        var validator = new JwtSettingsValidator(config);

        var settings = config
            .GetSection(JwtSettings.SectionName)
            .Get<JwtSettings>()!;

        var result = validator.Validate(Options.DefaultName, settings);

        Assert.True(result.Failed);
        Assert.Contains("ExpiryMinutes", result.FailureMessage);
    }

    [Fact]
    public async Task HostStartup_InvalidJwtConfiguration_ThrowsOptionsValidationException()
    {
        var invalidDict = CreateValidConfigDictionary();

        invalidDict[$"{JwtSettings.SectionName}:Secret"] = "too-short";

        using var host = new HostBuilder()
            .ConfigureAppConfiguration(configuration =>
                configuration.AddInMemoryCollection(invalidDict))
            .ConfigureServices((context, services) =>
                services.AddAuth(context.Configuration))
            .Build();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(
            () => host.StartAsync());

        Assert.Contains("Secret", exception.Message);
        Assert.DoesNotContain("too-short", exception.Message);
    }

    [Fact]
    public void JwtTokenService_ValidSettings_GeneratesValidHs256TokenWithExpectedClaimsAndExpiry()
    {
        var settings = Options.Create(new JwtSettings
        {
            Secret = ValidSecret,
            Issuer = ValidIssuer,
            Audience = ValidAudience,
            ExpiryMinutes = ValidExpiryMinutes
        });

        var tokenService = new JwtTokenService(settings);

        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            Email = "user@example.com",
            FullName = "Test User",
            PasswordHash = "test-password-hash",
            Role = Roles.Admin,
            CreatedAt = DateTime.UtcNow
        };

        var beforeCreation = DateTime.UtcNow;

        var tokenString = tokenService.GenerateToken(user);

        var handler = new JwtSecurityTokenHandler();

        var validationParams = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = ValidIssuer,

            ValidateAudience = true,
            ValidAudience = ValidAudience,

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ValidSecret)),

            ClockSkew = TimeSpan.FromSeconds(5)
        };

        var principal = handler.ValidateToken(
            tokenString,
            validationParams,
            out var validatedToken);

        var jwtToken = Assert.IsType<JwtSecurityToken>(validatedToken);

        Assert.Equal(SecurityAlgorithms.HmacSha256, jwtToken.Header.Alg);
        Assert.Equal(ValidIssuer, jwtToken.Issuer);
        Assert.Contains(ValidAudience, jwtToken.Audiences);

        Assert.Equal(userId.ToString(), jwtToken.Subject);

        Assert.Contains(
            principal.Claims,
            claim => claim.Type == ClaimTypes.Role
                     && claim.Value == Roles.Admin);

        var expectedExpiry = beforeCreation.AddMinutes(ValidExpiryMinutes);

        Assert.InRange(
            jwtToken.ValidTo,
            expectedExpiry.AddSeconds(-5),
            expectedExpiry.AddSeconds(10));
    }
}
