using Municipality.Organizations;
using Municipality.Teams;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Municipality.EntityFrameworkCore;

internal static class TeamModelConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<Team>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "Teams", MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(TeamConsts.NameMaxLength);

            /* Matches the visibility of EfCoreTeamRepository.FindByNameAsync, which never sees soft
             * deleted rows: a deleted team must not keep a name reserved. */
            b.HasIndex(x => new { x.MunicipalityId, x.Name })
                .IsUnique()
                .HasDatabaseName("UX_AppTeams_MunicipalityId_Name")
                .HasFilter(ModelFilterSql.NotDeleted);

            b.HasIndex(x => x.MunicipalityId);

            b.HasOne<Organization>()
                .WithMany(navigationExpression: null)
                .HasForeignKey(x => x.MunicipalityId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<EmployeeTeamAssignment>(b =>
        {
            b.ToTable(
                MunicipalityConsts.DbTablePrefix + "EmployeeTeamAssignments",
                MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            /* At most one current team per employee. */
            b.HasIndex(x => x.EmployeeId)
                .IsUnique()
                .HasFilter(ModelFilterSql.CurrentAssignment);

            b.HasIndex(x => x.TeamId)
                .HasFilter(ModelFilterSql.CurrentAssignment);

            b.HasOne<Team>()
                .WithMany(navigationExpression: null)
                .HasForeignKey(x => x.TeamId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SupervisorTeamAssignment>(b =>
        {
            b.ToTable(
                MunicipalityConsts.DbTablePrefix + "SupervisorTeamAssignments",
                MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            /* At most one current team per supervisor and at most one current supervisor per team. */
            b.HasIndex(x => x.SupervisorId)
                .IsUnique()
                .HasFilter(ModelFilterSql.CurrentAssignment);

            b.HasIndex(x => x.TeamId)
                .IsUnique()
                .HasFilter(ModelFilterSql.CurrentAssignment);

            b.HasOne<Team>()
                .WithMany(navigationExpression: null)
                .HasForeignKey(x => x.TeamId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
