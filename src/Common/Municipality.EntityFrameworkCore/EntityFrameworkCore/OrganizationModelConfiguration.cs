using Municipality.Organizations;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Municipality.EntityFrameworkCore;

internal static class OrganizationModelConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<Organization>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "Organizations", MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(OrganizationConsts.NameMaxLength);

            b.HasIndex(x => x.ParentOrganizationId);
            b.HasIndex(x => x.Type);

            b.HasOne<Organization>()
                .WithMany(navigationExpression: null)
                .HasForeignKey(x => x.ParentOrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<UserOrganizationAssignment>(b =>
        {
            b.ToTable(
                MunicipalityConsts.DbTablePrefix + "UserOrganizationAssignments",
                MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            /* At most one current organization per user; closed rows stay as history. */
            b.HasIndex(x => x.UserId)
                .IsUnique()
                .HasFilter(ModelFilterSql.CurrentAssignment);

            b.HasIndex(x => x.OrganizationId)
                .HasFilter(ModelFilterSql.CurrentAssignment);

            b.HasOne<Organization>()
                .WithMany(navigationExpression: null)
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
