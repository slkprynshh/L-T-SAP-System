using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SAPAuthorizationSystem.Constants;

namespace SAPAuthorizationSystem.ViewModels;

public class SAPAuthorizationRequestInputModel
{
    [Display(Name = "Request Type")]
    [Required(ErrorMessage = "Please select a request type.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid request type.")]
    public int? RequestTypeID { get; set; }

    [Display(Name = "Company")]
    [Required(ErrorMessage = "Please select a company.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid company.")]
    public int? CompanyID { get; set; }

    [Display(Name = "Unit")]
    [Required(ErrorMessage = "Please select a unit.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid unit.")]
    public int? UnitID { get; set; }

    [Display(Name = "SAP Module")]
    [Required(ErrorMessage = "Please select a SAP module.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid SAP module.")]
    public int? ModuleID { get; set; }

    [Display(Name = "Process")]
    [Required(ErrorMessage = "Please select a process.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid process.")]
    public int? ProcessID { get; set; }

    [Display(Name = "Plant")]
    [StringLength(AppConstants.MaxAuthFieldLength, ErrorMessage = "Plant cannot exceed 500 characters.")]
    public string? Plant { get; set; }

    [Display(Name = "Purchasing Group")]
    [StringLength(AppConstants.MaxAuthFieldLength, ErrorMessage = "Purchasing Group cannot exceed 500 characters.")]
    public string? PurchasingGroup { get; set; }

    [Display(Name = "Profit Center")]
    [StringLength(AppConstants.MaxAuthFieldLength, ErrorMessage = "Profit Center cannot exceed 500 characters.")]
    public string? ProfitCenter { get; set; }

    [Display(Name = "Cost Center")]
    [StringLength(AppConstants.MaxAuthFieldLength, ErrorMessage = "Cost Center cannot exceed 500 characters.")]
    public string? CostCenter { get; set; }

    [Display(Name = "Currency")]
    [StringLength(AppConstants.MaxAuthFieldLength, ErrorMessage = "Currency cannot exceed 500 characters.")]
    public string? Currency { get; set; } = "All";

    [Display(Name = "Remarks")]
    [StringLength(AppConstants.MaxRemarksLength, ErrorMessage = "Remarks cannot exceed 500 characters.")]
    public string? Remarks { get; set; }

    [Display(Name = "Supporting Attachment")]
    public IFormFile? Attachment { get; set; }

    /// <summary>
    /// Server-issued idempotency key to prevent duplicate request submissions.
    /// </summary>
    [StringLength(100)]
    public string? IdempotencyKey { get; set; }
}
