namespace SAPAuthorizationSystem.ViewModels;

public class ApproverViewModel
{
    public string PsNo { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class EmployeeProfileViewModel
{
    public string PsNo { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int DepartmentID { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public bool IsAdmin { get; set; }
}

public class DropdownItemViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
