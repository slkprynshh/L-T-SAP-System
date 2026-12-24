namespace SAPAuthorizationSystem.Constants;

public static class AppConstants
{
    public const long MaxAttachmentSizeBytes = 5L * 1024 * 1024; // 5,242,880 bytes
    public const int MaxRemarksLength = 500;
    public const int MaxAuthFieldLength = 500;
    public const int DefaultPageSize = 15;

    public static readonly string[] ValidCurrencies =
    {
        "All", "INR", "USD", "EUR", "GBP", "AED", "JPY", "SGD"
    };
}
