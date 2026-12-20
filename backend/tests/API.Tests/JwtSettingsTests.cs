using RuntimeInvestigation.API.Models;
using Xunit;

namespace API.Tests;

public class JwtSettingsTests
{
    [Fact]
    public void ResolveSigningKey_DevelopmentWithoutKey_UsesDevOnlyDefault()
    {
        var key = JwtSettings.ResolveSigningKey(null, isDevelopment: true);
        Assert.False(string.IsNullOrWhiteSpace(key));
        Assert.True(key.Length >= 32);
    }

    [Fact]
    public void ResolveSigningKey_ProductionWithoutKey_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            JwtSettings.ResolveSigningKey(null, isDevelopment: false));
        Assert.Throws<InvalidOperationException>(() =>
            JwtSettings.ResolveSigningKey("   ", isDevelopment: false));
    }

    [Fact]
    public void ResolveSigningKey_ProductionWithDevKey_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            JwtSettings.ResolveSigningKey(JwtSettings.DevelopmentOnlySigningKey, isDevelopment: false));
        Assert.Throws<InvalidOperationException>(() =>
            JwtSettings.ResolveSigningKey("SuperSecretDevelopmentSigningKey123!", isDevelopment: false));
    }

    [Fact]
    public void ResolveSigningKey_ProductionWithShortKey_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            JwtSettings.ResolveSigningKey("too-short", isDevelopment: false));
    }

    [Fact]
    public void ResolveSigningKey_ProductionWithStrongKey_ReturnsIt()
    {
        const string key = "a-strong-production-signing-key-0123456789";
        Assert.Equal(key, JwtSettings.ResolveSigningKey(key, isDevelopment: false));
    }
}
