namespace SAPAuthorizationSystem.Models;

public class Unit
{
    public int UnitID { get; set; }
    public int CompanyID { get; set; }
    public string UnitCode { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public Company? Company { get; set; }
    public ICollection<HODAssignment> HODAssignments { get; set; } = new List<HODAssignment>();
    public ICollection<SAPAuthorizationRequest> Requests { get; set; } = new List<SAPAuthorizationRequest>();
}
