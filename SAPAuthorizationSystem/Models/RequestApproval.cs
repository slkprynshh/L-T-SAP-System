namespace SAPAuthorizationSystem.Models;

public class RequestApproval
{
    public int ApprovalID { get; set; }
    public int RequestID { get; set; }
    public string ApproverRole { get; set; } = string.Empty;
    public string ApproverPsNo { get; set; } = string.Empty;
    public string ApprovalStatus { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ActionDate { get; set; }

    public SAPAuthorizationRequest? Request { get; set; }
    public Employee? Approver { get; set; }
}
