using System;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Uow;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.SqlServer;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Studio;
using Municipality.EntityFrameworkCore.Categories;
using Municipality.EntityFrameworkCore.Issues;
using Municipality.EntityFrameworkCore.Notifications;
using Municipality.EntityFrameworkCore.Organizations;
using Municipality.EntityFrameworkCore.SupportRequests;
using Municipality.EntityFrameworkCore.Teams;
using Municipality.Categories;
using Municipality.Issues;
using Municipality.Notifications;
using Municipality.Organizations;
using Municipality.SupportRequests;
using Municipality.Teams;

namespace Municipality.EntityFrameworkCore;

[DependsOn(
    typeof(MunicipalityDomainModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpSettingManagementEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreSqlServerModule),
    typeof(AbpBackgroundJobsEntityFrameworkCoreModule),
    typeof(AbpAuditLoggingEntityFrameworkCoreModule),
    typeof(AbpFeatureManagementEntityFrameworkCoreModule),
    typeof(AbpIdentityEntityFrameworkCoreModule),
    typeof(AbpOpenIddictEntityFrameworkCoreModule),
    typeof(BlobStoringDatabaseEntityFrameworkCoreModule)
    )]
public class MunicipalityEntityFrameworkCoreModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {

        MunicipalityEfCoreEntityExtensionMappings.Configure();
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<MunicipalityDbContext>(options =>
        {
                /* Remove "includeAllEntities: true" to create
                 * default repositories only for aggregate roots */
            options.AddDefaultRepositories(includeAllEntities: true);

            options.AddRepository<Organization, EfCoreOrganizationRepository>();
            options.AddRepository<UserOrganizationAssignment, EfCoreUserOrganizationAssignmentRepository>();
            options.AddRepository<Team, EfCoreTeamRepository>();
            options.AddRepository<EmployeeTeamAssignment, EfCoreEmployeeTeamAssignmentRepository>();
            options.AddRepository<SupervisorTeamAssignment, EfCoreSupervisorTeamAssignmentRepository>();
            options.AddRepository<Category, EfCoreCategoryRepository>();
            options.AddRepository<SubCategory, EfCoreSubCategoryRepository>();
            options.AddRepository<Issue, EfCoreIssueRepository>();
            options.AddRepository<SupportRequest, EfCoreSupportRequestRepository>();
            options.AddRepository<InAppNotification, EfCoreNotificationRepository>();
        });

        if (AbpStudioAnalyzeHelper.IsInAnalyzeMode)
        {
            return;
        }

        Configure<AbpDbContextOptions>(options =>
        {
            /* The main point to change your DBMS.
             * See also MunicipalityDbContextFactory for EF Core tooling. */

            options.UseSqlServer();

        });
        
    }
}
