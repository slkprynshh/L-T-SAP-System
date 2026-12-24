namespace SAPAuthorizationSystem.Models;

public class PowerUser
{
    public int PowerUserID { get; set; }
    public int ProcessID { get; set; }
    public string PsNo { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public Process? Process { get; set; }
    public Employee? Employee { get; set; }
}
