using Microsoft.EntityFrameworkCore;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Municipality.Categories;
using Municipality.Issues;
using Municipality.Notifications;
using Municipality.Organizations;
using Municipality.SupportRequests;
using Municipality.Teams;

namespace Municipality.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ConnectionStringName("Default")]
public class MunicipalityDbContext :
    AbpDbContext<MunicipalityDbContext>,
    IIdentityDbContext
{
    /* Add DbSet properties for your Aggregate Roots / Entities here. */


    #region Entities from the modules

    /* Notice: We only implemented IIdentityProDbContext 
     * and replaced them for this DbContext. This allows you to perform JOIN
     * queries for the entities of these modules over the repositories easily. You
     * typically don't need that for other modules. But, if you need, you can
     * implement the DbContext interface of the needed module and use ReplaceDbContext
     * attribute just like IIdentityProDbContext .
     *
     * More info: Replacing a DbContext of a module ensures that the related module
     * uses this DbContext on runtime. Otherwise, it will use its own DbContext class.
     */

    // Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }

    #endregion

    public DbSet<Organization> Organizations { get; set; }
    public DbSet<UserOrganizationAssignment> UserOrganizationAssignments { get; set; }
    public DbSet<Team> Teams { get; set; }
    public DbSet<EmployeeTeamAssignment> EmployeeTeamAssignments { get; set; }
    public DbSet<SupervisorTeamAssignment> SupervisorTeamAssignments { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<SubCategory> SubCategories { get; set; }
    public DbSet<Issue> Issues { get; set; }
    public DbSet<IssueImage> IssueImages { get; set; }
    public DbSet<ResolutionAttempt> ResolutionAttempts { get; set; }
    public DbSet<ResolutionAttachment> ResolutionAttachments { get; set; }
    public DbSet<IssueTeamAssignment> IssueTeamAssignments { get; set; }
    public DbSet<IssueStatusHistory> IssueStatusHistories { get; set; }
    public DbSet<IssuePriorityHistory> IssuePriorityHistories { get; set; }
    public DbSet<SupportRequest> SupportRequests { get; set; }
    public DbSet<InAppNotification> Notifications { get; set; }

    public MunicipalityDbContext(DbContextOptions<MunicipalityDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureFeatureManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureBlobStoring();

        builder.ConfigureMunicipality();
    }
}
