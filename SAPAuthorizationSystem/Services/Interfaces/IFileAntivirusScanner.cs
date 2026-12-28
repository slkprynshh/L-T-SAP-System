namespace SAPAuthorizationSystem.Services.Interfaces;

public record ScanResult(bool IsClean, string? ThreatName = null, string? ErrorMessage = null);

public interface IFileAntivirusScanner
{
    Task<ScanResult> ScanAsync(Stream content, string fileName, CancellationToken cancellationToken = default);
}
