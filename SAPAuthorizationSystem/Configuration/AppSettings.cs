using SAPAuthorizationSystem.Constants;

namespace SAPAuthorizationSystem.Configuration;

public class AttachmentSettings
{
    public const string SectionName = "AttachmentSettings";

    public string StoragePath { get; set; } = "App_Data/Attachments";
    public long MaxFileSizeBytes { get; set; } = AppConstants.MaxAttachmentSizeBytes;
    public string[] AllowedExtensions { get; set; } =
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png"
    };
}

public class EmailSettings
{
    public const string SectionName = "EmailSettings";

    public bool Enabled { get; set; }
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public bool UseStartTls { get; set; } = true;
    public string SenderAddress { get; set; } = string.Empty;
    public string SenderDisplayName { get; set; } = "Shakti - SAP Authorization System";
    public string SmtpUsername { get; set; } = string.Empty;
    public string SmtpPassword { get; set; } = string.Empty;
    public string FinalApprovalRecipient { get; set; } = string.Empty;
    public string[] FinalApprovalCc { get; set; } = Array.Empty<string>();
    public string PortalBaseUrl { get; set; } = string.Empty;
}
