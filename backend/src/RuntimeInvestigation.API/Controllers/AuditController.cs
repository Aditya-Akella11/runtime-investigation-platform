using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuntimeInvestigation.API.Services;

namespace RuntimeInvestigation.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class AuditController : ControllerBase
{
    private readonly AuditLog _audit;

    public AuditController(AuditLog audit) => _audit = audit;

    /// <summary>Audit entries in chronological order, optionally filtered by subject.</summary>
    [HttpGet]
    public ActionResult<IReadOnlyList<AuditLogEntry>> Get([FromQuery] string? subjectId) =>
        Ok(string.IsNullOrWhiteSpace(subjectId) ? _audit.GetAll() : _audit.GetBySubject(subjectId));
}
