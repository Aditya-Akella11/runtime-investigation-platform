using System.Collections.Concurrent;

namespace RuntimeInvestigation.API.Services;

/// <summary>
/// Append-only in-memory audit trail for investigation/probe lifecycle
/// transitions. Entries are returned in chronological (sequence) order.
/// Persistence is future work; the contract is what the UI/tests rely on.
/// </summary>
public sealed class AuditLog
{
    private readonly ConcurrentQueue<AuditLogEntry> _entries = new();
    private long _sequence;

    public void Record(string eventType, string subjectId, string message)
    {
        var seq = Interlocked.Increment(ref _sequence);
        _entries.Enqueue(new AuditLogEntry(
            seq, Guid.NewGuid().ToString("N"), eventType, subjectId, message, DateTimeOffset.UtcNow));
    }

    public IReadOnlyList<AuditLogEntry> GetAll() =>
        _entries.OrderBy(e => e.Sequence).ToArray();

    public IReadOnlyList<AuditLogEntry> GetBySubject(string subjectId) =>
        _entries.Where(e => e.SubjectId == subjectId).OrderBy(e => e.Sequence).ToArray();
}

public sealed record AuditLogEntry(
    long Sequence,
    string Id,
    string EventType,
    string SubjectId,
    string Message,
    DateTimeOffset CreatedAt);
