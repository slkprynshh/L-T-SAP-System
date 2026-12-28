using Microsoft.Extensions.Logging;
using SAPAuthorizationSystem.Services.Interfaces;

namespace SAPAuthorizationSystem.Services;

/// <summary>
/// DEV-ONLY no-op scanner strictly registered when ASPNETCORE_ENVIRONMENT == Development.
/// Logs clearly that malware scanning was skipped locally.
/// </summary>
public sealed class DevelopmentNoOpAntivirusScanner : IFileAntivirusScanner
{
    private readonly ILogger<DevelopmentNoOpAntivirusScanner> _logger;

    public DevelopmentNoOpAntivirusScanner(ILogger<DevelopmentNoOpAntivirusScanner> logger)
    {
        _logger = logger;
    }

    public Task<ScanResult> ScanAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("DEV-ONLY: Antivirus scan skipped for uploaded file {FileName}. Configure corporate AV/ICAP scanner for production.", fileName);
        return Task.FromResult(new ScanResult(IsClean: true));
    }
}

/// <summary>
/// Fail-closed production adapter placeholder ready for corporate ICAP / AV integration.
/// Rejects unscanned uploads until a real scanning engine is wired in.
/// </summary>
public sealed class FailClosedAntivirusScanner : IFileAntivirusScanner
{
    private readonly ILogger<FailClosedAntivirusScanner> _logger;

    public FailClosedAntivirusScanner(ILogger<FailClosedAntivirusScanner> logger)
    {
        _logger = logger;
    }

    public Task<ScanResult> ScanAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        _logger.LogError("Fail-closed: No production antivirus scanner is configured. Rejecting upload {FileName}.", fileName);
        return Task.FromResult(new ScanResult(
            IsClean: false,
            ErrorMessage: "File security scanning is temporarily unavailable. Upload rejected."));
    }
}
