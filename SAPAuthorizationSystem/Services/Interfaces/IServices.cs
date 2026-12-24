using Microsoft.AspNetCore.Http;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Services.Interfaces;

public interface IMasterDataService
{
    Task<IReadOnlyList<DropdownItemViewModel>> GetActiveRequestTypesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DropdownItemViewModel>> GetActiveCompaniesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DropdownItemViewModel>> GetUnitsByCompanyAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DropdownItemViewModel>> GetActiveModulesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DropdownItemViewModel>> GetProcessesByModuleAsync(int moduleId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DropdownItemViewModel>> GetActiveDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<ApproverResult> GetPowerUserByProcessAsync(int processId, CancellationToken cancellationToken = default);
    Task<ApproverResult> GetHODByOrganizationAsync(int companyId, int unitId, int departmentId, CancellationToken cancellationToken = default);
}

public record ApproverResult(bool Success, ApproverViewModel? Approver, string? ErrorMessage);

public interface IEmployeeService
{
    Task<EmployeeProfileViewModel?> GetByPsNoAsync(string psNo, CancellationToken cancellationToken = default);
    Task<EmployeeProfileViewModel?> ResolveAuthenticatedEmployeeAsync(System.Security.Claims.ClaimsPrincipal user, CancellationToken cancellationToken = default);
    Task<int> GetPendingApprovalCountAsync(string psNo, CancellationToken cancellationToken = default);
}

public interface IAttachmentService
{
    ServiceResult<bool> ValidateAttachment(IFormFile? file);
    Task<SavedAttachmentInfo> SaveToPrivateStorageAsync(IFormFile file, CancellationToken cancellationToken = default);
    void DeleteFileSafe(string storagePath);
    Task<AttachmentDownloadResult?> OpenAuthorizedAttachmentAsync(int attachmentId, string requesterPsNo, bool isAdmin, CancellationToken cancellationToken = default);
}

public record SavedAttachmentInfo(
    string OriginalFileName,
    string StoredFileName,
    string ContentType,
    string FileExtension,
    long FileSizeBytes,
    string StoragePath);

public record AttachmentDownloadResult(
    Stream FileStream,
    string OriginalFileName,
    string ContentType);

public interface IEmailService
{
    Task<bool> SendAsync(
        string to,
        IReadOnlyCollection<string> cc,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default);

    Task<bool> SendRequestSubmittedAsync(RequestDetailsViewModel request, string powerUserEmail, string hodEmail, CancellationToken cancellationToken = default);
    Task<bool> SendPowerUserApprovedAsync(RequestDetailsViewModel request, string hodEmail, CancellationToken cancellationToken = default);
    Task<bool> SendRejectedAsync(RequestDetailsViewModel request, string rejectedByRole, string? comments, CancellationToken cancellationToken = default);
    Task<bool> SendFinalApprovedAsync(RequestDetailsViewModel request, CancellationToken cancellationToken = default);
}

public interface IRequestService
{
    Task<ServiceResult<int>> SubmitRequestAsync(
        SAPAuthorizationRequestInputModel input,
        EmployeeProfileViewModel employee,
        CancellationToken cancellationToken = default);

    Task<PagedResult<RequestStatusViewModel>> GetEmployeeRequestsAsync(
        string employeePsNo,
        RequestQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<RequestDetailsViewModel?> GetAuthorizedRequestDetailsAsync(
        int requestId,
        EmployeeProfileViewModel currentUser,
        CancellationToken cancellationToken = default);

    Task<ReportsSummaryViewModel> GetReportsSummaryAsync(
        EmployeeProfileViewModel currentUser,
        CancellationToken cancellationToken = default);
}

public interface IApprovalService
{
    Task<PagedResult<RequestStatusViewModel>> GetApproverRequestsAsync(
        string approverPsNo,
        string? statusFilter,
        string? searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RequestDetailsViewModel>> ApproveAsync(
        int requestId,
        EmployeeProfileViewModel approver,
        string? comments,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RequestDetailsViewModel>> RejectAsync(
        int requestId,
        EmployeeProfileViewModel approver,
        string? comments,
        CancellationToken cancellationToken = default);
}
