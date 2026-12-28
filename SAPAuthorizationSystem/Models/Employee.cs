namespace SAPAuthorizationSystem.Models;

public class Employee
{
    public string PsNo { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int DepartmentID { get; set; }
    public string? Designation { get; set; }
    public string? DomainUsername { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsActive { get; set; } = true;
    public string? AssignedPowerUserPsNo { get; set; }
    public string? AssignedHodPsNo { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public Department? Department { get; set; }
    public ICollection<PowerUser> PowerUserAssignments { get; set; } = new List<PowerUser>();
    public ICollection<HODAssignment> HODAssignments { get; set; } = new List<HODAssignment>();
    public ICollection<SAPAuthorizationRequest> SubmittedRequests { get; set; } = new List<SAPAuthorizationRequest>();
    public ICollection<RequestApproval> Approvals { get; set; } = new List<RequestApproval>();
    public ICollection<RequestAttachment> UploadedAttachments { get; set; } = new List<RequestAttachment>();
}
