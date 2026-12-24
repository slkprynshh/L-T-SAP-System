namespace SAPAuthorizationSystem.Models;

public class Company
{
    public int CompanyID { get; set; }
    public string CompanyCode { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ICollection<Unit> Units { get; set; } = new List<Unit>();
    public ICollection<HODAssignment> HODAssignments { get; set; } = new List<HODAssignment>();
    public ICollection<SAPAuthorizationRequest> Requests { get; set; } = new List<SAPAuthorizationRequest>();
}
