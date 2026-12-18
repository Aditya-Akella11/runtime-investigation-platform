using Microsoft.Extensions.DependencyInjection;
using RuntimeInvestigation.Application.Features.Probes;
using RuntimeInvestigation.Domain.Entities;
using RuntimeInvestigation.Shared.Contracts;

namespace RuntimeInvestigation.API.Services;

public sealed class MockAgentProbeDispatcher : IProbeDispatcher, IAgentDispatcher
{
    private readonly DemoWorkflowStore _store;
    private readonly AuditLog? _audit;
    private readonly IServiceScopeFactory? _scopeFactory;

    public MockAgentProbeDispatcher(
        DemoWorkflowStore store,
        AuditLog? audit = null,
        IServiceScopeFactory? scopeFactory = null)
    {
        _store = store;
        _audit = audit;
        _scopeFactory = scopeFactory;
    }

    public Task<AgentRegistrationCommand> RegisterAsync(string agentId, IReadOnlyList<string> capabilities, CancellationToken cancellationToken = default)
    {
        _store.AddAudit("AgentRegistered", agentId, $"Agent '{agentId}' registered with the mock dispatcher.");
        return Task.FromResult(new AgentRegistrationCommand(agentId, capabilities, AgentProtocol.Version));
    }

    public Task<ProbeActivationCommand> DeployAsync(string probeId, string application, string targetClass, string targetMethod, DateTimeOffset expiresAtUtc, CancellationToken cancellationToken = default)
    {
        _store.AddAudit("ProbeDispatched", probeId, $"Probe '{probeId}' dispatched to the mock agent.");
        return Task.FromResult(new ProbeActivationCommand(probeId, application, targetClass, targetMethod, expiresAtUtc, AgentProtocol.Version));
    }

    public Task<ProbeRemovalCommand> RemoveAsync(string probeId, string reason, CancellationToken cancellationToken = default)
    {
        _store.AddAudit("ProbeRemovalDispatched", probeId, $"Probe '{probeId}' removal dispatched. Reason: {reason}");
        return Task.FromResult(new ProbeRemovalCommand(probeId, reason, AgentProtocol.Version));
    }

    public Task<AgentRegistrationAck> RegisterAgentAsync(AgentRegistrationCommand command, CancellationToken cancellationToken = default)
    {
        _store.AddAudit("AgentRegistered", command.AgentId, $"Agent '{command.AgentId}' registered with protocol {command.ProtocolVersion}.");
        return Task.FromResult(new AgentRegistrationAck(command.AgentId, AgentProtocol.Version, command.Capabilities, true));
    }

    public async Task<ProbeActivationAck> DeployProbeAsync(ProbeActivationCommand command, CancellationToken cancellationToken = default)
    {
        _store.AddAudit("ProbeDispatched", command.ProbeId, $"Probe '{command.ProbeId}' on {command.TargetClass}.{command.TargetMethod} dispatched to mock agent (simulated).");
        _audit?.Record("ProbeActivated", command.ProbeId,
            $"Probe activated on {command.Application} {command.TargetClass}.{command.TargetMethod} via mock agent (simulated).");

        // Simulated evidence, explicitly labelled Source=simulated. Real agent
        // evidence arrives via the evidence ingestion endpoint in later issues.
        if (_scopeFactory is not null)
        {
            using var scope = _scopeFactory.CreateScope();
            var results = scope.ServiceProvider.GetService<IProbeResultRepository>();
            if (results is not null)
            {
                await results.AddRangeAsync(new[]
                {
                    new ProbeResult(
                        command.ProbeId,
                        Guid.NewGuid().ToString("N"),
                        $"{command.TargetClass}.{command.TargetMethod}",
                        new Dictionary<string, string>
                        {
                            ["CustomerId"] = "[redacted]",
                            ["Amount"] = "120",
                            ["Gateway"] = "Timeout",
                            ["Retry"] = "1"
                        },
                        "Timeout",
                        842.0,
                        DateTime.UtcNow,
                        EvidenceSource.Simulated)
                }, cancellationToken);
                _audit?.Record("EvidenceCaptured", command.ProbeId,
                    "Simulated evidence captured by mock agent (not real instrumentation).");
            }
        }

        return new ProbeActivationAck(command.ProbeId, "Active", AgentProtocol.Version, true);
    }

    public Task<ProbeRemovalAck> RemoveProbeAsync(ProbeRemovalCommand command, CancellationToken cancellationToken = default)
    {
        _store.AddAudit("ProbeRemovalDispatched", command.ProbeId, $"Probe '{command.ProbeId}' removal dispatched. Reason: {command.Reason}");
        _audit?.Record("ProbeDeactivated", command.ProbeId, $"Probe deactivated. Reason: {command.Reason}");
        return Task.FromResult(new ProbeRemovalAck(command.ProbeId, "Removed", AgentProtocol.Version, true));
    }

    public Task<ProbeActivationAck> DispatchActivationAsync(ProbeActivationCommand command, CancellationToken cancellationToken = default) =>
        DeployProbeAsync(command, cancellationToken);

    public Task<ProbeRemovalAck> DispatchRemovalAsync(ProbeRemovalCommand command, CancellationToken cancellationToken = default) =>
        RemoveProbeAsync(command, cancellationToken);
}
