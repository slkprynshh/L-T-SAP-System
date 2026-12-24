namespace SAPAuthorizationSystem.Models;

public class HODAssignment
{
    public int HODAssignmentID { get; set; }
    public int CompanyID { get; set; }
    public int UnitID { get; set; }
    public int DepartmentID { get; set; }
    public string PsNo { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public Company? Company { get; set; }
    public Unit? Unit { get; set; }
    public Department? Department { get; set; }
    public Employee? Employee { get; set; }
}
