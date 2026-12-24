namespace SAPAuthorizationSystem.Constants;

public static class RequestStatuses
{
    public const string PendingPowerUser = "PendingPowerUser";
    public const string PendingHOD = "PendingHOD";
    public const string Approved = "Approved";
    public const string RejectedByPowerUser = "RejectedByPowerUser";
    public const string RejectedByHOD = "RejectedByHOD";

    public static readonly IReadOnlyList<string> All = new[]
    {
        PendingPowerUser,
        PendingHOD,
        Approved,
        RejectedByPowerUser,
        RejectedByHOD
    };

    public static string GetDisplayLabel(string status) => status switch
    {
        PendingPowerUser => "Pending Power User Approval",
        PendingHOD => "Pending HOD Approval",
        Approved => "Approved",
        RejectedByPowerUser => "Rejected by Power User",
        RejectedByHOD => "Rejected by HOD",
        _ => status
    };

    public static string GetBadgeCssClass(string status) => status switch
    {
        PendingPowerUser => "status-badge status-pending-pu",
        PendingHOD => "status-badge status-pending-hod",
        Approved => "status-badge status-approved",
        RejectedByPowerUser => "status-badge status-rejected",
        RejectedByHOD => "status-badge status-rejected",
        _ => "status-badge"
    };
}
