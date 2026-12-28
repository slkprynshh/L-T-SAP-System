using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SAPAuthorizationSystem.Configuration;
using SAPAuthorizationSystem.Constants;
using SAPAuthorizationSystem.Data;
using SAPAuthorizationSystem.Services;
using SAPAuthorizationSystem.ViewModels;
using Xunit;

namespace SAPAuthorizationSystem.Tests;

public class ValidationAndConstantsTests
{
    private static IList<ValidationResult> ValidateModel(object model)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(model);
        Validator.TryValidateObject(model, context, results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void RequestStatuses_DisplayLabels_MatchSpecification()
    {
        Assert.Equal("Pending Power User Approval", RequestStatuses.GetDisplayLabel(RequestStatuses.PendingPowerUser));
        Assert.Equal("Pending HOD Approval", RequestStatuses.GetDisplayLabel(RequestStatuses.PendingHOD));
        Assert.Equal("Approved", RequestStatuses.GetDisplayLabel(RequestStatuses.Approved));
        Assert.Equal("Rejected by Power User", RequestStatuses.GetDisplayLabel(RequestStatuses.RejectedByPowerUser));
        Assert.Equal("Rejected by HOD", RequestStatuses.GetDisplayLabel(RequestStatuses.RejectedByHOD));
    }

    [Fact]
    public void InputModel_MissingMandatoryFields_FailsValidation()
    {
        var input = new SAPAuthorizationRequestInputModel();
        var results = ValidateModel(input);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(SAPAuthorizationRequestInputModel.RequestTypeID)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(SAPAuthorizationRequestInputModel.CompanyID)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(SAPAuthorizationRequestInputModel.ModuleID)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(SAPAuthorizationRequestInputModel.ProcessID)));
    }

    [Fact]
    public void InputModel_Remarks500Characters_Accepted()
    {
        var input = CreateValidInput();
        input.Remarks = new string('A', 500);
        var results = ValidateModel(input);
        Assert.Empty(results);
    }

    [Fact]
    public void InputModel_Remarks501Characters_Rejected()
    {
        var input = CreateValidInput();
        input.Remarks = new string('A', 501);
        var results = ValidateModel(input);
        Assert.Contains(results, r => r.ErrorMessage == "Remarks cannot exceed 500 characters.");
    }

    [Fact]
    public void InputModel_LeadingZerosInSapCodes_ArePreservedAsStrings()
    {
        var input = CreateValidInput();
        input.Plant = "0042";
        input.CostCenter = "00012345";
        input.ProfitCenter = "009900";
        input.PurchasingGroup = "007";

        Assert.Equal("0042", input.Plant);
        Assert.Equal("00012345", input.CostCenter);
        Assert.Equal("009900", input.ProfitCenter);
        Assert.Equal("007", input.PurchasingGroup);
    }

    [Fact]
    public void AttachmentService_ValidPdfAtExact5MbLimit_Accepted()
    {
        var service = CreateAttachmentService();
        var bytes = new byte[AppConstants.MaxAttachmentSizeBytes];
        Encoding.ASCII.GetBytes("%PDF-1.7").CopyTo(bytes, 0);

        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "Attachment", "evidence.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var result = service.ValidateAttachment(file);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public void AttachmentService_FileExceeding5Mb_Rejected()
    {
        var service = CreateAttachmentService();
        var bytes = new byte[AppConstants.MaxAttachmentSizeBytes + 1];
        Encoding.ASCII.GetBytes("%PDF-1.7").CopyTo(bytes, 0);

        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "Attachment", "large.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var result = service.ValidateAttachment(file);
        Assert.False(result.Succeeded);
        Assert.Equal("Attachment size cannot exceed 5 MB.", result.ErrorMessage);
    }

    [Fact]
    public void AttachmentService_SpoofedPdfContent_Rejected()
    {
        var service = CreateAttachmentService();
        var bytes = Encoding.ASCII.GetBytes("NOT_A_REAL_PDF_FILE");

        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "Attachment", "fake.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var result = service.ValidateAttachment(file);
        Assert.False(result.Succeeded);
    }

    [Fact]
    public void AttachmentService_DisallowedExtension_Rejected()
    {
        var service = CreateAttachmentService();
        var bytes = Encoding.ASCII.GetBytes("MZ_EXE");

        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "Attachment", "script.exe")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/octet-stream"
        };

        var result = service.ValidateAttachment(file);
        Assert.False(result.Succeeded);
    }

    private static SAPAuthorizationRequestInputModel CreateValidInput() => new()
    {
        RequestTypeID = 1,
        CompanyID = 1,
        ModuleID = 1,
        ProcessID = 1,
        Currency = "All"
    };

    private static AttachmentService CreateAttachmentService()
    {
        var root = Path.Combine(Path.GetTempPath(), "ShaktiTest_" + Guid.NewGuid().ToString("N"));
        var webRoot = Path.Combine(root, "wwwroot");
        Directory.CreateDirectory(webRoot);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=SAPAuthorizationDB;Trusted_Connection=True;")
            .Options;
        var dbContext = new ApplicationDbContext(options);

        var settings = Options.Create(new AttachmentSettings
        {
            StoragePath = Path.Combine(root, "App_Data", "Attachments"),
            MaxFileSizeBytes = AppConstants.MaxAttachmentSizeBytes
        });

        var env = new FakeHostEnvironment(root, webRoot);
        return new AttachmentService(
            dbContext,
            settings,
            env,
            new DevelopmentNoOpAntivirusScanner(NullLogger<DevelopmentNoOpAntivirusScanner>.Instance),
            NullLogger<AttachmentService>.Instance);
    }

    private sealed class FakeHostEnvironment : IWebHostEnvironment
    {
        public FakeHostEnvironment(string contentRoot, string webRoot)
        {
            ContentRootPath = contentRoot;
            WebRootPath = webRoot;
            ContentRootFileProvider = new NullFileProvider();
            WebRootFileProvider = new NullFileProvider();
        }

        public string ApplicationName { get; set; } = "SAPAuthorizationSystem.Tests";
        public IFileProvider WebRootFileProvider { get; set; }
        public string WebRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; }
        public IFileProvider ContentRootFileProvider { get; set; }
    }
}
