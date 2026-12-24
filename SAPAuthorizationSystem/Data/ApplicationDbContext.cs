using Microsoft.EntityFrameworkCore;
using SAPAuthorizationSystem.Models;

namespace SAPAuthorizationSystem.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<SAPModule> SAPModules => Set<SAPModule>();
    public DbSet<RequestType> RequestTypes => Set<RequestType>();
    public DbSet<Process> Processes => Set<Process>();
    public DbSet<PowerUser> PowerUsers => Set<PowerUser>();
    public DbSet<HODAssignment> HODAssignments => Set<HODAssignment>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<SAPAuthorizationRequest> SAPAuthorizationRequests => Set<SAPAuthorizationRequest>();
    public DbSet<RequestApproval> RequestApprovals => Set<RequestApproval>();
    public DbSet<RequestAttachment> RequestAttachments => Set<RequestAttachment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
