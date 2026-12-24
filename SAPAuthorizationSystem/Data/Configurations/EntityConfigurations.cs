using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SAPAuthorizationSystem.Models;

namespace SAPAuthorizationSystem.Data.Configurations;

public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Company", "dbo");
        builder.HasKey(x => x.CompanyID);
        builder.Property(x => x.CompanyID).UseIdentityColumn();
        builder.Property(x => x.CompanyCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => x.CompanyCode).IsUnique().HasDatabaseName("UQ_Company_CompanyCode");
    }
}

public class SAPModuleConfiguration : IEntityTypeConfiguration<SAPModule>
{
    public void Configure(EntityTypeBuilder<SAPModule> builder)
    {
        builder.ToTable("SAPModule", "dbo");
        builder.HasKey(x => x.ModuleID);
        builder.Property(x => x.ModuleID).UseIdentityColumn();
        builder.Property(x => x.ModuleCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ModuleName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => x.ModuleCode).IsUnique().HasDatabaseName("UQ_SAPModule_ModuleCode");
    }
}

public class RequestTypeConfiguration : IEntityTypeConfiguration<RequestType>
{
    public void Configure(EntityTypeBuilder<RequestType> builder)
    {
        builder.ToTable("RequestType", "dbo");
        builder.HasKey(x => x.RequestTypeID);
        builder.Property(x => x.RequestTypeID).UseIdentityColumn();
        builder.Property(x => x.RequestTypeCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.RequestTypeName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => x.RequestTypeCode).IsUnique().HasDatabaseName("UQ_RequestType_RequestTypeCode");
    }
}

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Department", "dbo");
        builder.HasKey(x => x.DepartmentID);
        builder.Property(x => x.DepartmentID).UseIdentityColumn();
        builder.Property(x => x.DepartmentCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.DepartmentName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => x.DepartmentCode).IsUnique().HasDatabaseName("UQ_Department_DepartmentCode");
    }
}

public class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        builder.ToTable("Unit", "dbo");
        builder.HasKey(x => x.UnitID);
        builder.Property(x => x.UnitID).UseIdentityColumn();
        builder.Property(x => x.UnitCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.UnitName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => new { x.CompanyID, x.UnitCode }).IsUnique().HasDatabaseName("UQ_Unit_Company_UnitCode");
        builder.HasIndex(x => new { x.CompanyID, x.UnitID }).IsUnique().HasDatabaseName("UQ_Unit_Company_UnitID");
        builder.HasOne(x => x.Company)
            .WithMany(c => c.Units)
            .HasForeignKey(x => x.CompanyID)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProcessConfiguration : IEntityTypeConfiguration<Process>
{
    public void Configure(EntityTypeBuilder<Process> builder)
    {
        builder.ToTable("Process", "dbo");
        builder.HasKey(x => x.ProcessID);
        builder.Property(x => x.ProcessID).UseIdentityColumn();
        builder.Property(x => x.ProcessCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ProcessName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => new { x.ModuleID, x.ProcessCode }).IsUnique().HasDatabaseName("UQ_Process_Module_ProcessCode");
        builder.HasIndex(x => new { x.ModuleID, x.ProcessID }).IsUnique().HasDatabaseName("UQ_Process_Module_ProcessID");
        builder.HasOne(x => x.Module)
            .WithMany(m => m.Processes)
            .HasForeignKey(x => x.ModuleID)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employee", "dbo");
        builder.HasKey(x => x.PsNo);
        builder.Property(x => x.PsNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Designation).HasMaxLength(150);
        builder.Property(x => x.DomainUsername).HasMaxLength(200);
        builder.Property(x => x.IsAdmin).HasDefaultValue(false);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => x.DomainUsername)
            .IsUnique()
            .HasFilter("[DomainUsername] IS NOT NULL")
            .HasDatabaseName("UX_Employee_DomainUsername");
        builder.HasOne(x => x.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(x => x.DepartmentID)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PowerUserConfiguration : IEntityTypeConfiguration<PowerUser>
{
    public void Configure(EntityTypeBuilder<PowerUser> builder)
    {
        builder.ToTable("PowerUser", "dbo");
        builder.HasKey(x => x.PowerUserID);
        builder.Property(x => x.PowerUserID).UseIdentityColumn();
        builder.Property(x => x.PsNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => x.ProcessID)
            .IsUnique()
            .HasFilter("[IsActive] = 1")
            .HasDatabaseName("UX_PowerUser_ActiveProcess");
        builder.HasOne(x => x.Process)
            .WithMany(p => p.PowerUsers)
            .HasForeignKey(x => x.ProcessID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Employee)
            .WithMany(e => e.PowerUserAssignments)
            .HasForeignKey(x => x.PsNo)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class HODAssignmentConfiguration : IEntityTypeConfiguration<HODAssignment>
{
    public void Configure(EntityTypeBuilder<HODAssignment> builder)
    {
        builder.ToTable("HODAssignment", "dbo");
        builder.HasKey(x => x.HODAssignmentID);
        builder.Property(x => x.HODAssignmentID).UseIdentityColumn();
        builder.Property(x => x.PsNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => new { x.CompanyID, x.UnitID, x.DepartmentID })
            .IsUnique()
            .HasFilter("[IsActive] = 1")
            .HasDatabaseName("UX_HODAssignment_ActiveOrg");
        builder.HasOne(x => x.Company)
            .WithMany(c => c.HODAssignments)
            .HasForeignKey(x => x.CompanyID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Unit)
            .WithMany(u => u.HODAssignments)
            .HasForeignKey(x => new { x.CompanyID, x.UnitID })
            .HasPrincipalKey(u => new { u.CompanyID, u.UnitID })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Department)
            .WithMany(d => d.HODAssignments)
            .HasForeignKey(x => x.DepartmentID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Employee)
            .WithMany(e => e.HODAssignments)
            .HasForeignKey(x => x.PsNo)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SAPAuthorizationRequestConfiguration : IEntityTypeConfiguration<SAPAuthorizationRequest>
{
    public void Configure(EntityTypeBuilder<SAPAuthorizationRequest> builder)
    {
        builder.ToTable("SAPAuthorizationRequest", "dbo", t =>
        {
            t.HasCheckConstraint(
                "CK_SAPAuthReq_RequestStatus",
                "[RequestStatus] IN (N'PendingPowerUser', N'PendingHOD', N'Approved', N'RejectedByPowerUser', N'RejectedByHOD')");
            t.HasCheckConstraint(
                "CK_SAPAuthReq_RemarksLen",
                "[Remarks] IS NULL OR LEN([Remarks]) <= 500");
        });

        builder.HasKey(x => x.RequestID);
        builder.Property(x => x.RequestID).UseIdentityColumn();
        builder.Property(x => x.EmployeePsNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.PowerUserPsNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.HODPsNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.CurrentApproverPsNo).HasMaxLength(50);
        builder.Property(x => x.Plant).HasMaxLength(500);
        builder.Property(x => x.PurchasingGroup).HasMaxLength(500);
        builder.Property(x => x.ProfitCenter).HasMaxLength(500);
        builder.Property(x => x.CostCenter).HasMaxLength(500);
        builder.Property(x => x.Currency).HasMaxLength(500);
        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.Property(x => x.RequestStatus).HasMaxLength(40).IsRequired();
        builder.Property(x => x.IdempotencyKey).HasMaxLength(100);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.UpdatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.CompletedDate).HasPrecision(3);

        builder.HasIndex(x => x.IdempotencyKey)
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL")
            .HasDatabaseName("UX_SAPAuthReq_IdempotencyKey");
        builder.HasIndex(x => new { x.EmployeePsNo, x.CreatedDate }).HasDatabaseName("IX_SAPAuthReq_EmployeePsNo");
        builder.HasIndex(x => new { x.RequestStatus, x.CurrentApproverPsNo }).HasDatabaseName("IX_SAPAuthReq_Approvers");

        builder.HasOne(x => x.RequestType)
            .WithMany(rt => rt.Requests)
            .HasForeignKey(x => x.RequestTypeID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Employee)
            .WithMany(e => e.SubmittedRequests)
            .HasForeignKey(x => x.EmployeePsNo)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Department)
            .WithMany(d => d.Requests)
            .HasForeignKey(x => x.DepartmentID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Company)
            .WithMany(c => c.Requests)
            .HasForeignKey(x => x.CompanyID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Unit)
            .WithMany(u => u.Requests)
            .HasForeignKey(x => new { x.CompanyID, x.UnitID })
            .HasPrincipalKey(u => new { u.CompanyID, u.UnitID })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Module)
            .WithMany(m => m.Requests)
            .HasForeignKey(x => x.ModuleID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Process)
            .WithMany(p => p.Requests)
            .HasForeignKey(x => new { x.ModuleID, x.ProcessID })
            .HasPrincipalKey(p => new { p.ModuleID, p.ProcessID })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PowerUser)
            .WithMany()
            .HasForeignKey(x => x.PowerUserPsNo)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.HOD)
            .WithMany()
            .HasForeignKey(x => x.HODPsNo)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CurrentApprover)
            .WithMany()
            .HasForeignKey(x => x.CurrentApproverPsNo)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RequestApprovalConfiguration : IEntityTypeConfiguration<RequestApproval>
{
    public void Configure(EntityTypeBuilder<RequestApproval> builder)
    {
        builder.ToTable("RequestApproval", "dbo", t =>
        {
            t.HasCheckConstraint("CK_RequestApproval_Role", "[ApproverRole] IN (N'PowerUser', N'HOD')");
            t.HasCheckConstraint("CK_RequestApproval_Status", "[ApprovalStatus] IN (N'Pending', N'Approved', N'Rejected')");
            t.HasCheckConstraint("CK_RequestApproval_CommentsLen", "[Comments] IS NULL OR LEN([Comments]) <= 500");
        });

        builder.HasKey(x => x.ApprovalID);
        builder.Property(x => x.ApprovalID).UseIdentityColumn();
        builder.Property(x => x.ApproverRole).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ApproverPsNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ApprovalStatus).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Comments).HasMaxLength(500);
        builder.Property(x => x.CreatedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.ActionDate).HasPrecision(3);

        builder.HasIndex(x => new { x.RequestID, x.ApproverRole })
            .IsUnique()
            .HasDatabaseName("UQ_RequestApproval_Request_Role");

        builder.HasOne(x => x.Request)
            .WithMany(r => r.Approvals)
            .HasForeignKey(x => x.RequestID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Approver)
            .WithMany(e => e.Approvals)
            .HasForeignKey(x => x.ApproverPsNo)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RequestAttachmentConfiguration : IEntityTypeConfiguration<RequestAttachment>
{
    public void Configure(EntityTypeBuilder<RequestAttachment> builder)
    {
        builder.ToTable("RequestAttachment", "dbo", t =>
        {
            t.HasCheckConstraint("CK_RequestAttachment_FileSize", "[FileSizeBytes] BETWEEN 1 AND 5242880");
        });

        builder.HasKey(x => x.AttachmentID);
        builder.Property(x => x.AttachmentID).UseIdentityColumn();
        builder.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.StoredFileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
        builder.Property(x => x.FileExtension).HasMaxLength(20).IsRequired();
        builder.Property(x => x.StoragePath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.UploadedByPsNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.UploadedDate).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(x => x.StoredFileName)
            .IsUnique()
            .HasDatabaseName("UQ_RequestAttachment_StoredFileName");

        builder.HasOne(x => x.Request)
            .WithMany(r => r.Attachments)
            .HasForeignKey(x => x.RequestID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.UploadedBy)
            .WithMany(e => e.UploadedAttachments)
            .HasForeignKey(x => x.UploadedByPsNo)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
