using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RuntimeInvestigation.Application.Features.Applications;
using RuntimeInvestigation.Application.Features.Templates;
using RuntimeInvestigation.Application.Features.Users;
using RuntimeInvestigation.Domain.Entities;

namespace RuntimeInvestigation.Infrastructure.Persistence;

/// <summary>
/// Idempotent demo seed: one tenant, demo Admin/Investigator users, the
/// PaymentApi application, and the three built-in templates. Safe to run on
/// every startup; existing records are detected and left untouched.
/// Demo credentials are documented in README and are demo-only.
/// </summary>
public static class DemoSeeder
{
    public const string DemoTenantId = "default"; // matches AuthController default tenant for demo logins
    public const string DemoApplicationName = "PaymentApi";
    public const string DemoAdminEmail = "admin@demo.local";
    public const string DemoInvestigatorEmail = "investigator@demo.local";

    public static async Task SeedAsync(
        IUserRepository users,
        IApplicationRepository applications,
        ITemplateRepository templates,
        CancellationToken cancellationToken = default)
    {
        await SeedUserAsync(users, DemoAdminEmail, "Demo Admin", UserRole.Admin, cancellationToken);
        await SeedUserAsync(users, DemoInvestigatorEmail, "Demo Investigator", UserRole.Investigator, cancellationToken);

        var existingApps = await applications.GetAllAsync(cancellationToken);
        if (!existingApps.Any(a => string.Equals(a.Name, DemoApplicationName, StringComparison.OrdinalIgnoreCase)))
        {
            await applications.AddAsync(
                new ApplicationEntity(DemoApplicationName, "Controlled demo payment application with intentional failure modes."),
                cancellationToken);
        }

        await TemplateSeeder.SeedAsync(templates, cancellationToken);
    }

    private static async Task SeedUserAsync(
        IUserRepository users, string email, string name, UserRole role, CancellationToken cancellationToken)
    {
        var existing = await users.GetByEmailAsync(DemoTenantId, email, cancellationToken);
        if (existing is null)
        {
            await users.CreateAsync(new TenantUser(DemoTenantId, email, name, role), cancellationToken);
        }
    }
}
