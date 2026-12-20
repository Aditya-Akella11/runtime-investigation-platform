using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using RuntimeInvestigation.Application.Features.Applications;
using RuntimeInvestigation.Application.Features.Investigations;
using RuntimeInvestigation.Application.Features.Probes;
using RuntimeInvestigation.Application.Features.Templates;
using RuntimeInvestigation.Application.Features.Users;
using RuntimeInvestigation.Infrastructure.Persistence;
using RuntimeInvestigation.Infrastructure.Persistence.Repositories;
using Xunit;

namespace API.Tests;

/// <summary>
/// Issue #5: the full demo story in one test — seed, login, create from
/// template, submit, approve, activate probe, simulated evidence, deactivate,
/// and an audit trail containing every transition in order.
/// </summary>
public class EndToEndWorkflowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public EndToEndWorkflowTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                Replace<IInvestigationRepository, InMemoryInvestigationRepository>(services);
                Replace<IProbeRepository, InMemoryProbeRepository>(services);
                Replace<IProbeResultRepository, InMemoryProbeResultRepository>(services);
                Replace<ITemplateRepository, InMemoryTemplateRepository>(services);
                Replace<IUserRepository, InMemoryUserRepository>(services);
                Replace<IApplicationRepository, InMemoryApplicationRepository>(services);
            });
        });
    }

    private static void Replace<TService, TImpl>(IServiceCollection services)
        where TService : class where TImpl : class, TService
    {
        foreach (var d in services.Where(d => d.ServiceType == typeof(TService)).ToList())
        {
            services.Remove(d);
        }
        services.AddSingleton<TService, TImpl>();
    }

    [Fact]
    public async Task FullWorkflow_TemplateToApprovalToProbeToEvidenceToAudit()
    {
        // Seed demo data (idempotent) directly against the in-memory repos.
        using (var scope = _factory.Services.CreateScope())
        {
            await DemoSeeder.SeedAsync(
                scope.ServiceProvider.GetRequiredService<IUserRepository>(),
                scope.ServiceProvider.GetRequiredService<IApplicationRepository>(),
                scope.ServiceProvider.GetRequiredService<ITemplateRepository>());
        }

        var investigator = await LoginAsync("investigator");
        var admin = await LoginAsync("admin");

        // Templates are seeded.
        var templates = await investigator.GetFromJsonAsync<JsonElement>("/api/templates");
        Assert.Equal(3, templates.GetArrayLength());
        var templateId = templates[0].GetProperty("id").GetString();

        // Create investigation from template.
        var createResponse = await investigator.PostAsJsonAsync("/api/investigations/from-template", new
        {
            TemplateId = templateId,
            ApplicationId = "PaymentApi",
            Title = "E2E payment investigation"
        });
        createResponse.EnsureSuccessStatusCode();
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var investigationId = created.GetProperty("investigation").GetProperty("id").GetString();
        var probes = created.GetProperty("probes");
        Assert.True(probes.GetArrayLength() > 0);
        var probeId = probes[0].GetProperty("id").GetString();

        // Submit as investigator, approve as admin.
        var submit = await investigator.PostAsync($"/api/investigations/{investigationId}/submit", null);
        submit.EnsureSuccessStatusCode();
        var approve = await admin.PostAsJsonAsync($"/api/investigations/{investigationId}/approve", new { });
        approve.EnsureSuccessStatusCode();
        var approved = await approve.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Active", approved.GetProperty("approvalStatus").GetString());

        // Activate probe -> simulated evidence is captured and labelled.
        var activate = await investigator.PostAsync($"/api/probes/{probeId}/activate?application=PaymentApi", null);
        activate.EnsureSuccessStatusCode();

        var results = await investigator.GetFromJsonAsync<JsonElement>($"/api/probes/{probeId}/results");
        Assert.True(results.GetArrayLength() > 0, "expected simulated evidence after activation");
        Assert.Equal("simulated", results[0].GetProperty("source").GetString());

        // Deactivate.
        var deactivate = await investigator.PostAsync($"/api/probes/{probeId}/deactivate?reason=E2E%20done", null);
        deactivate.EnsureSuccessStatusCode();
        var deactivated = await deactivate.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Removed", deactivated.GetProperty("status").GetString());

        // Audit trail contains every transition, in order.
        var audit = await admin.GetFromJsonAsync<JsonElement>("/api/audit");
        var events = audit.EnumerateArray().Select(e => e.GetProperty("eventType").GetString()).ToList();
        var expected = new[]
        {
            "InvestigationCreatedFromTemplate",
            "InvestigationSubmittedForApproval",
            "InvestigationApproved",
            "ProbeActivated",
            "EvidenceCaptured",
            "ProbeDeactivated"
        };
        var positions = expected.Select(e => events.IndexOf(e)).ToList();
        Assert.All(positions, p => Assert.True(p >= 0, $"missing audit event; got [{string.Join(", ", events)}]"));
        Assert.Equal(positions.OrderBy(p => p).ToList(), positions);
    }

    private async Task<HttpClient> LoginAsync(string username)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/token",
            new { Username = username, Password = "password" });
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token.GetProperty("accessToken").GetString());
        return client;
    }
}
