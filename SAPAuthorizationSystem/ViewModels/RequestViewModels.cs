using System.ComponentModel.DataAnnotations;
using SAPAuthorizationSystem.Constants;

namespace SAPAuthorizationSystem.ViewModels;

public class ApprovalInputModel
{
    [Required]
    [Range(1, int.MaxValue)]
    public int RequestID { get; set; }

    [Display(Name = "Comments")]
    [StringLength(AppConstants.MaxRemarksLength, ErrorMessage = "Comments cannot exceed 500 characters.")]
    public string? Comments { get; set; }
}

public class RequestStatusViewModel
{
    public int RequestID { get; set; }
    public string RequestTypeName { get; set; } = string.Empty;
    public string EmployeePsNo { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public string PowerUserPsNo { get; set; } = string.Empty;
    public string PowerUserName { get; set; } = string.Empty;
    public string HODPsNo { get; set; } = string.Empty;
    public string HODName { get; set; } = string.Empty;
    public string? CurrentApproverPsNo { get; set; }
    public string RequestStatus { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public bool CanCurrentUserAct { get; set; }
    public string? ActionRole { get; set; }
}

public class RequestDetailsViewModel
{
    public int RequestID { get; set; }
    public string RequestTypeName { get; set; } = string.Empty;
    public string EmployeePsNo { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeEmail { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public string PowerUserPsNo { get; set; } = string.Empty;
    public string PowerUserName { get; set; } = string.Empty;
    public string HODPsNo { get; set; } = string.Empty;
    public string HODName { get; set; } = string.Empty;
    public string? CurrentApproverPsNo { get; set; }

    public string? Plant { get; set; }
    public string? PurchasingGroup { get; set; }
    public string? ProfitCenter { get; set; }
    public string? CostCenter { get; set; }
    public string? Currency { get; set; }
    public string? Remarks { get; set; }

    public string RequestStatus { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }
    public DateTime? CompletedDate { get; set; }

    public bool CanApproveOrReject { get; set; }
    public string? ActiveApproverRole { get; set; }

    public IReadOnlyList<ApprovalStageViewModel> Timeline { get; set; } = Array.Empty<ApprovalStageViewModel>();
    public IReadOnlyList<AttachmentViewModel> Attachments { get; set; } = Array.Empty<AttachmentViewModel>();
}

public class ApprovalStageViewModel
{
    public string StageName { get; set; } = string.Empty;
    public string? ApproverRole { get; set; }
    public string AssignedName { get; set; } = string.Empty;
    public string AssignedPsNo { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // Submitted | Pending | Approved | Rejected | NotReached
    public DateTime? ActionDate { get; set; }
    public string? Comments { get; set; }
}

public class AttachmentViewModel
{
    public int AttachmentID { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedDate { get; set; }
}

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 1;
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}

public class ServiceResult<T>
{
    public bool Succeeded { get; init; }
    public T? Data { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ErrorField { get; init; }
    public string? WarningMessage { get; init; }

    public static ServiceResult<T> Ok(T data, string? warningMessage = null) =>
        new() { Succeeded = true, Data = data, WarningMessage = warningMessage };

    public static ServiceResult<T> Fail(string errorMessage, string? errorField = null) =>
        new() { Succeeded = false, ErrorMessage = errorMessage, ErrorField = errorField };
}

public class RequestQueryFilter
{
    public string? SearchTerm { get; set; }
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
}

public class ReportsSummaryViewModel
{
    public int TotalRequests { get; set; }
    public int PendingPowerUserCount { get; set; }
    public int PendingHODCount { get; set; }
    public int ApprovedCount { get; set; }
    public int RejectedCount { get; set; }
    public IReadOnlyList<ModuleBreakdownItem> ByModule { get; set; } = Array.Empty<ModuleBreakdownItem>();
    public IReadOnlyList<CompanyBreakdownItem> ByCompany { get; set; } = Array.Empty<CompanyBreakdownItem>();
}

public class ModuleBreakdownItem
{
    public string ModuleName { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class CompanyBreakdownItem
{
    public string CompanyName { get; set; } = string.Empty;
    public int Count { get; set; }
}
