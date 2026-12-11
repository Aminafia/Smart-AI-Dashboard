/*
    SectionName → Identifies the configuration section
    Secret → used for signing token
    Issuer → who created token
    Audience → who can use token
    ExpiryMinutes → token lifetime
*/
namespace Infrastructure.Auth;

/// <summary>
/// Configuration values for JWT.
/// Loaded from appsettings.json.
/// </summary>
public class JwtSettings
{
    public const String SectionName = "JwtSettings";
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; }
}
