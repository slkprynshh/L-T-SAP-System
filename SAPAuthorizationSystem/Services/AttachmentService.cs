using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SAPAuthorizationSystem.Configuration;
using SAPAuthorizationSystem.Constants;
using SAPAuthorizationSystem.Data;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Services;

public class AttachmentService : IAttachmentService
{
    private static readonly Dictionary<string, HashSet<string>> AllowedMimeTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = new(StringComparer.OrdinalIgnoreCase) { "application/pdf" },
            [".doc"] = new(StringComparer.OrdinalIgnoreCase) { "application/msword", "application/octet-stream" },
            [".docx"] = new(StringComparer.OrdinalIgnoreCase)
            {
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                "application/zip",
                "application/octet-stream"
            },
            [".xls"] = new(StringComparer.OrdinalIgnoreCase) { "application/vnd.ms-excel", "application/octet-stream" },
            [".xlsx"] = new(StringComparer.OrdinalIgnoreCase)
            {
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "application/zip",
                "application/octet-stream"
            },
            [".jpg"] = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg" },
            [".jpeg"] = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg" },
            [".png"] = new(StringComparer.OrdinalIgnoreCase) { "image/png" }
        };

    private readonly ApplicationDbContext _context;
    private readonly AttachmentSettings _settings;
    private readonly string _storageRootFullPath;
    private readonly IFileAntivirusScanner _antivirusScanner;
    private readonly ILogger<AttachmentService> _logger;

    public AttachmentService(
        ApplicationDbContext context,
        IOptions<AttachmentSettings> settings,
        IWebHostEnvironment environment,
        IFileAntivirusScanner antivirusScanner,
        ILogger<AttachmentService> logger)
    {
        _context = context;
        _settings = settings.Value;
        _antivirusScanner = antivirusScanner;
        _logger = logger;

        var configuredPath = string.IsNullOrWhiteSpace(_settings.StoragePath)
            ? "App_Data/Attachments"
            : _settings.StoragePath;

        var combined = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath);

        _storageRootFullPath = Path.GetFullPath(combined);

        // Guardrail: never allow attachment storage inside wwwroot
        var webRoot = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"));
        if (_storageRootFullPath.StartsWith(webRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Confidential attachments must not be stored inside wwwroot.");
        }
    }

    public ServiceResult<bool> ValidateAttachment(IFormFile? file)
    {
        if (file is null)
        {
            return ServiceResult<bool>.Ok(true);
        }

        if (file.Length <= 0)
        {
            return ServiceResult<bool>.Fail("Please select a valid attachment.", "Input.Attachment");
        }

        var maxSize = _settings.MaxFileSizeBytes > 0 ? _settings.MaxFileSizeBytes : AppConstants.MaxAttachmentSizeBytes;
        if (file.Length > maxSize)
        {
            return ServiceResult<bool>.Fail("Attachment size cannot exceed 5 MB.", "Input.Attachment");
        }

        var safeOriginalName = Path.GetFileName(file.FileName ?? string.Empty);
        var extension = Path.GetExtension(safeOriginalName).ToLowerInvariant();

        var allowed = _settings.AllowedExtensions.Length > 0
            ? new HashSet<string>(_settings.AllowedExtensions, StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(AllowedMimeTypes.Keys, StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(extension) || !allowed.Contains(extension) || !AllowedMimeTypes.ContainsKey(extension))
        {
            return ServiceResult<bool>.Fail(
                $"Invalid file format ({(string.IsNullOrEmpty(extension) ? "unknown" : extension)}). Allowed formats: PDF, DOC, DOCX, XLS, XLSX, JPG, JPEG, PNG.",
                "Input.Attachment");
        }

        if (!string.IsNullOrWhiteSpace(file.ContentType) &&
            AllowedMimeTypes.TryGetValue(extension, out var mimeSet) &&
            !mimeSet.Contains(file.ContentType))
        {
            return ServiceResult<bool>.Fail("The uploaded file MIME type does not match its extension.", "Input.Attachment");
        }

        using var stream = file.OpenReadStream();
        var header = new byte[8];
        var read = stream.Read(header, 0, header.Length);
        if (!HasValidSignature(header.AsSpan(0, read), extension))
        {
            return ServiceResult<bool>.Fail("The uploaded file content does not match a valid supported file format.", "Input.Attachment");
        }

        return ServiceResult<bool>.Ok(true);
    }

    public async Task<SavedAttachmentInfo> SaveToPrivateStorageAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var originalFileName = Path.GetFileName(file.FileName);
        if (originalFileName.Length > 260)
        {
            var extKeep = Path.GetExtension(originalFileName);
            originalFileName = originalFileName[..(260 - extKeep.Length)] + extKeep;
        }

        // Antivirus scan hook before persisting any uploaded file to storage
        await using (var scanStream = file.OpenReadStream())
        {
            var scanResult = await _antivirusScanner.ScanAsync(scanStream, originalFileName, cancellationToken);
            if (!scanResult.IsClean)
            {
                throw new InvalidOperationException(scanResult.ErrorMessage ?? "Uploaded file failed security scanning.");
            }
        }

        Directory.CreateDirectory(_storageRootFullPath);

        var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var fullTargetPath = Path.GetFullPath(Path.Combine(_storageRootFullPath, storedFileName));

        if (!fullTargetPath.StartsWith(_storageRootFullPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid attachment target path.");
        }

        try
        {
            await using var output = new FileStream(fullTargetPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await file.CopyToAsync(output, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save attachment to private storage.");
            DeleteFileSafe(fullTargetPath);
            throw;
        }

        return new SavedAttachmentInfo(
            OriginalFileName: originalFileName,
            StoredFileName: storedFileName,
            ContentType: string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            FileExtension: extension,
            FileSizeBytes: file.Length,
            StoragePath: fullTargetPath);
    }

    public void DeleteFileSafe(string storagePath)
    {
        if (string.IsNullOrWhiteSpace(storagePath))
        {
            return;
        }

        try
        {
            var fullPath = Path.GetFullPath(storagePath);
            if (fullPath.StartsWith(_storageRootFullPath, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to delete temporary attachment file.");
        }
    }

    public async Task<AttachmentDownloadResult?> OpenAuthorizedAttachmentAsync(
        int attachmentId,
        string requesterPsNo,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var record = await _context.RequestAttachments
            .AsNoTracking()
            .Include(a => a.Request)
            .Where(a => a.AttachmentID == attachmentId)
            .SingleOrDefaultAsync(cancellationToken);

        if (record?.Request is null)
        {
            return null;
        }

        var req = record.Request;
        var isOwner = string.Equals(req.EmployeePsNo, requesterPsNo, StringComparison.OrdinalIgnoreCase);
        var isPowerUser = string.Equals(req.PowerUserPsNo, requesterPsNo, StringComparison.OrdinalIgnoreCase);
        var isHodAllowed = string.Equals(req.HODPsNo, requesterPsNo, StringComparison.OrdinalIgnoreCase)
                           && req.RequestStatus is RequestStatuses.PendingHOD or RequestStatuses.Approved or RequestStatuses.RejectedByHOD;

        if (!isOwner && !isPowerUser && !isHodAllowed && !isAdmin)
        {
            _logger.LogWarning("Unauthorized attachment download attempt for AttachmentID {AttachmentId} by PsNo {PsNo}", attachmentId, requesterPsNo);
            return null;
        }

        var fullPath = Path.GetFullPath(record.StoragePath);
        if (!fullPath.StartsWith(_storageRootFullPath, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
        {
            _logger.LogError("Attachment file missing on disk for AttachmentID {AttachmentId}", attachmentId);
            return null;
        }

        var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return new AttachmentDownloadResult(stream, Path.GetFileName(record.OriginalFileName), record.ContentType);
    }

    private static bool HasValidSignature(ReadOnlySpan<byte> header, string ext) => ext switch
    {
        ".pdf" => header.Length >= 4 && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46,
        ".png" => header.Length >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
        ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
        ".docx" or ".xlsx" => header.Length >= 4 && header[0] == 0x50 && header[1] == 0x4B &&
                              (header[2] == 0x03 || header[2] == 0x05 || header[2] == 0x07),
        ".doc" or ".xls" => header.Length >= 8 && header[0] == 0xD0 && header[1] == 0xCF &&
                            header[2] == 0x11 && header[3] == 0xE0,
        _ => false
    };
}
