namespace SAPAuthorizationSystem.Models;

public class Department
{
    public int DepartmentID { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    public ICollection<HODAssignment> HODAssignments { get; set; } = new List<HODAssignment>();
    public ICollection<SAPAuthorizationRequest> Requests { get; set; } = new List<SAPAuthorizationRequest>();
}
