namespace SAPAuthorizationSystem.Models;

public class RequestAttachment
{
    public int AttachmentID { get; set; }
    public int RequestID { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string FileExtension { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string StoragePath { get; set; } = string.Empty;
    public string UploadedByPsNo { get; set; } = string.Empty;
    public DateTime UploadedDate { get; set; } = DateTime.UtcNow;

    public SAPAuthorizationRequest? Request { get; set; }
    public Employee? UploadedBy { get; set; }
}
