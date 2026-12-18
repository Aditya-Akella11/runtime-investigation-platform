namespace RuntimeInvestigation.API.Models;

public sealed class JwtSettings
{
    /// <summary>
    /// Development-only fallback so local demo/tests run without setup.
    /// Rejected outside Development; never a real secret.
    /// </summary>
    public const string DevelopmentOnlySigningKey =
        "development-only-signing-key-do-not-use-in-production";

    // SHA-256 of the previously committed development key, so it stays rejected
    // outside Development without keeping the literal in source.
    private const string LegacyCommittedDevKeySha256 =
        "d85d824de6382913a30b5bfd99066a87539384cb5adf8b8e1a1821bd172ea588";

    public string Issuer { get; set; } = "RuntimeInvestigation";
    public string Audience { get; set; } = "RuntimeInvestigationClient";

    /// <summary>Supply via environment: Jwt__SigningKey. Not committed in appsettings.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public static string ResolveSigningKey(string? configuredKey, bool isDevelopment)
    {
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            if (isDevelopment)
            {
                return DevelopmentOnlySigningKey;
            }

            throw new InvalidOperationException(
                "Jwt:SigningKey is not configured. Set the Jwt__SigningKey environment variable " +
                "(at least 32 characters) outside Development.");
        }

        if (!isDevelopment &&
            (configuredKey == DevelopmentOnlySigningKey || IsLegacyCommittedDevKey(configuredKey)))
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey is set to a known development key. Set a unique Jwt__SigningKey " +
                "environment variable outside Development.");
        }

        if (!isDevelopment && configuredKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must be at least 32 characters outside Development.");
        }

        return configuredKey;
    }

    private static bool IsLegacyCommittedDevKey(string key)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(key));
        return Convert.ToHexString(hash).Equals(
            LegacyCommittedDevKeySha256, StringComparison.OrdinalIgnoreCase);
    }
}
