using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Infrastructure.Auth;

public sealed class JwtSettingsValidator : IValidateOptions<JwtSettings>
{
    public const int MinimumSecretBytes = 32; // 256 bits required for HS256
    private readonly IConfiguration _configuration;

    public JwtSettingsValidator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public ValidateOptionsResult Validate(string? name, JwtSettings options)
    {
        var section = _configuration.GetSection(JwtSettings.SectionName);
        if (!section.Exists())
        {
            return ValidateOptionsResult.Fail(
                $"Configuration section '{JwtSettings.SectionName}' is missing.");
        }

        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Secret))
        {
            failures.Add($"{JwtSettings.SectionName}:Secret must not be null or whitespace.");
        }
        else if (Encoding.UTF8.GetByteCount(options.Secret) < MinimumSecretBytes)
        {
            failures.Add(
                $"{JwtSettings.SectionName}:Secret must be at least {MinimumSecretBytes} UTF-8 bytes for HS256 signing.");
        }

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add($"{JwtSettings.SectionName}:Issuer must not be null or whitespace.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add($"{JwtSettings.SectionName}:Audience must not be null or whitespace.");
        }

        if (options.ExpiryMinutes <= 0)
        {
            failures.Add($"{JwtSettings.SectionName}:ExpiryMinutes must be greater than zero.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}