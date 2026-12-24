using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace SAPAuthorizationSystem.Services;

public interface IAuditService
{
    void LogSecurityEvent(string actionType, string? psNo, int? requestId = null, string? entityName = null, string? detail = null);
}

/// <summary>
/// Centralized structured security &amp; workflow audit logger.
/// Writes immutable JSON audit entries via ILogger (integrates with enterprise SIEM / log sinks)
/// without modifying the existing 12-table SAPAuthorizationDB schema unless dbo.AuditLog is approved.
/// </summary>
public class AuditService : IAuditService
{
    private readonly ILogger<AuditService> _logger;

    public AuditService(ILogger<AuditService> logger)
    {
        _logger = logger;
    }

    public void LogSecurityEvent(string actionType, string? psNo, int? requestId = null, string? entityName = null, string? detail = null)
    {
        var entry = JsonSerializer.Serialize(new
        {
            TimestampUtc = DateTime.UtcNow,
            ActionType = actionType,
            PsNo = psNo,
            RequestID = requestId,
            EntityName = entityName,
            Detail = detail
        });

        _logger.LogInformation("AUDIT_EVENT {AuditJson}", entry);
    }
}
