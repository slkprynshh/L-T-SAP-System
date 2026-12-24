namespace SAPAuthorizationSystem.Models;

public class Process
{
    public int ProcessID { get; set; }
    public int ModuleID { get; set; }
    public string ProcessCode { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public SAPModule? Module { get; set; }
    public ICollection<PowerUser> PowerUsers { get; set; } = new List<PowerUser>();
    public ICollection<SAPAuthorizationRequest> Requests { get; set; } = new List<SAPAuthorizationRequest>();
}
