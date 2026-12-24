namespace SAPAuthorizationSystem.Models;

public class SAPModule
{
    public int ModuleID { get; set; }
    public string ModuleCode { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ICollection<Process> Processes { get; set; } = new List<Process>();
    public ICollection<SAPAuthorizationRequest> Requests { get; set; } = new List<SAPAuthorizationRequest>();
}
