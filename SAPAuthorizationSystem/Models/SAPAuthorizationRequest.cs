namespace SAPAuthorizationSystem.Models;

public class SAPAuthorizationRequest
{
    public int RequestID { get; set; }
    public int RequestTypeID { get; set; }
    public string EmployeePsNo { get; set; } = string.Empty;
    public int DepartmentID { get; set; }
    public int CompanyID { get; set; }
    public int UnitID { get; set; }
    public int ModuleID { get; set; }
    public int ProcessID { get; set; }
    public string PowerUserPsNo { get; set; } = string.Empty;
    public string HODPsNo { get; set; } = string.Empty;
    public string? CurrentApproverPsNo { get; set; }

    public string? Plant { get; set; }
    public string? PurchasingGroup { get; set; }
    public string? ProfitCenter { get; set; }
    public string? CostCenter { get; set; }
    public string? Currency { get; set; }
    public string? Remarks { get; set; }

    public string RequestStatus { get; set; } = string.Empty;
    public string? IdempotencyKey { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedDate { get; set; }

    public RequestType? RequestType { get; set; }
    public Employee? Employee { get; set; }
    public Department? Department { get; set; }
    public Company? Company { get; set; }
    public Unit? Unit { get; set; }
    public SAPModule? Module { get; set; }
    public Process? Process { get; set; }
    public Employee? PowerUser { get; set; }
    public Employee? HOD { get; set; }
    public Employee? CurrentApprover { get; set; }

    public ICollection<RequestApproval> Approvals { get; set; } = new List<RequestApproval>();
    public ICollection<RequestAttachment> Attachments { get; set; } = new List<RequestAttachment>();
}
