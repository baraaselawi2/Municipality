using Municipality.Organizations;
using Municipality.SupportRequests;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Municipality.EntityFrameworkCore;

internal static class SupportRequestModelConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<SupportRequest>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "SupportRequests",
                MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Reason).IsRequired().HasMaxLength(SupportRequestConsts.ReasonMaxLength);
            b.Property(x => x.RequestedSupport)
                .IsRequired()
                .HasMaxLength(SupportRequestConsts.RequestedSupportMaxLength);
            b.Property(x => x.Outcome).HasMaxLength(SupportRequestConsts.OutcomeMaxLength);

            /* One live request per (issue, sender). The aggregate checks it first for a friendly
             * message; this index wins the race. */
            b.HasIndex(x => new { x.IssueId, x.FromOrganizationId })
                .IsUnique()
                .HasDatabaseName("UX_AppSupportRequests_IssueId_FromId_Open")
                .HasFilter(ModelFilterSql.OpenSupportRequest);

            b.HasIndex(x => x.ToOrganizationId);
            b.HasIndex(x => x.FromOrganizationId);
            b.HasIndex(x => x.IssueId);
            b.HasIndex(x => new { x.Status, x.Priority });

            b.HasOne<Organization>()
                .WithMany(navigationExpression: null)
                .HasForeignKey(x => x.FromOrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne<Organization>()
                .WithMany(navigationExpression: null)
                .HasForeignKey(x => x.ToOrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
