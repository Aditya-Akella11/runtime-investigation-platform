using RuntimeInvestigation.Domain.Entities;
using RuntimeInvestigation.Infrastructure.Persistence;
using RuntimeInvestigation.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Infrastructure.Tests;

public class DemoSeederTests
{
    [Fact]
    public async Task SeedAsync_CreatesTenantUsersApplicationAndTemplates()
    {
        var users = new InMemoryUserRepository();
        var apps = new InMemoryApplicationRepository();
        var templates = new InMemoryTemplateRepository();

        await DemoSeeder.SeedAsync(users, apps, templates);

        var seededUsers = await users.GetByTenantIdAsync(DemoSeeder.DemoTenantId);
        Assert.Equal(2, seededUsers.Count);
        Assert.Contains(seededUsers, u => u.Role == UserRole.Admin);
        Assert.Contains(seededUsers, u => u.Role == UserRole.Investigator);

        var seededApps = await apps.GetAllAsync();
        Assert.Contains(seededApps, a => a.Name == DemoSeeder.DemoApplicationName);

        var seededTemplates = await templates.GetAllAsync();
        Assert.Equal(3, seededTemplates.Count);
    }

    [Fact]
    public async Task SeedAsync_IsIdempotent()
    {
        var users = new InMemoryUserRepository();
        var apps = new InMemoryApplicationRepository();
        var templates = new InMemoryTemplateRepository();

        await DemoSeeder.SeedAsync(users, apps, templates);
        await DemoSeeder.SeedAsync(users, apps, templates);
        await DemoSeeder.SeedAsync(users, apps, templates);

        Assert.Equal(2, (await users.GetByTenantIdAsync(DemoSeeder.DemoTenantId)).Count);
        Assert.Single(await apps.GetAllAsync());
        Assert.Equal(3, (await templates.GetAllAsync()).Count);
    }
}
