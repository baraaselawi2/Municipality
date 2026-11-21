using Microsoft.EntityFrameworkCore;
using Volo.Abp;

namespace Municipality.EntityFrameworkCore;

/// <summary>
/// The composition root of the mapped model: each aggregate's tables are configured where they
/// belong, and this method only fixes the order they are applied in.
/// </summary>
public static class MunicipalityDbContextModelCreatingExtensions
{
    public static void ConfigureMunicipality(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        OrganizationModelConfiguration.Configure(builder);
        TeamModelConfiguration.Configure(builder);
        CategoryModelConfiguration.Configure(builder);
        IssueModelConfiguration.Configure(builder);
        SupportRequestModelConfiguration.Configure(builder);
        NotificationModelConfiguration.Configure(builder);
    }
}
