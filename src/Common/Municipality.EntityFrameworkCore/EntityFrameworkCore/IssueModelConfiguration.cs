using Municipality.Issues;
using Municipality.Organizations;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Municipality.EntityFrameworkCore;

internal static class IssueModelConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<Issue>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "Issues", MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.TrackingNumber)
                .IsRequired()
                .HasMaxLength(IssueConsts.TrackingNumberMaxLength);

            /* Nullable with a bounded length: a report filed before the field exists, or one filed
             * without text, stores NULL rather than an empty string. */
            b.Property(x => x.Description).HasMaxLength(IssueConsts.DescriptionMaxLength);

            b.OwnsOne(x => x.Location, location =>
            {
                location.Property(x => x.Latitude).HasColumnType("double precision").IsRequired();
                location.Property(x => x.Longitude).HasColumnType("double precision").IsRequired();
                location.Property(x => x.Address).HasMaxLength(IssueConsts.AddressMaxLength);
            });

            b.HasIndex(x => x.TrackingNumber)
                .IsUnique()
                .HasDatabaseName("UX_AppIssues_TrackingNumber")
                .HasFilter(ModelFilterSql.NotDeleted);

            /* The list queries this aggregate serves: a municipality's board by status, a
             * citizen's own reports, a team's queue. */
            b.HasIndex(x => new { x.MunicipalityId, x.Status });
            b.HasIndex(x => x.CitizenId);
            b.HasIndex(x => x.CurrentTeamId);
            b.HasIndex(x => x.CategoryId);
            b.HasIndex(x => x.SubCategoryId);
            b.HasIndex(x => new { x.Priority, x.CreationTime });

            b.HasOne<Organization>()
                .WithMany(navigationExpression: null)
                .HasForeignKey(x => x.MunicipalityId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasMany(x => x.Images)
                .WithOne()
                .HasForeignKey("IssueId")
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(x => x.ResolutionAttempts)
                .WithOne()
                .HasForeignKey("IssueId")
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(x => x.TeamAssignments)
                .WithOne()
                .HasForeignKey("IssueId")
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(x => x.StatusHistory)
                .WithOne()
                .HasForeignKey("IssueId")
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(x => x.PriorityHistory)
                .WithOne()
                .HasForeignKey("IssueId")
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<IssueImage>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "IssueImages", MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.FileName).IsRequired().HasMaxLength(256);
            b.Property(x => x.ContentType).IsRequired().HasMaxLength(128);
            b.Property(x => x.StorageKey).IsRequired().HasMaxLength(512);
        });

        builder.Entity<ResolutionAttempt>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "ResolutionAttempts", MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Description).IsRequired().HasMaxLength(IssueConsts.DescriptionMaxLength);
            b.Property(x => x.RejectionReason).HasMaxLength(IssueConsts.RejectionReasonMaxLength);

            /* The database's copy of "one submitted attempt per issue": the aggregate refuses a
             * second one, this index refuses two concurrent submissions. */
            b.HasIndex("IssueId")
                .IsUnique()
                .HasDatabaseName("UX_AppResolutionAttempts_IssueId_Open")
                .HasFilter(ModelFilterSql.OpenResolution);

            b.HasMany(x => x.Attachments)
                .WithOne()
                .HasForeignKey("ResolutionAttemptId")
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ResolutionAttachment>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "ResolutionAttachments",
                MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.FileName).IsRequired().HasMaxLength(256);
            b.Property(x => x.ContentType).IsRequired().HasMaxLength(128);
            b.Property(x => x.StorageKey).IsRequired().HasMaxLength(512);
        });

        builder.Entity<IssueTeamAssignment>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "IssueTeamAssignments",
                MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.HasIndex("IssueId");
            b.HasIndex(x => x.TeamId);
        });

        builder.Entity<IssueStatusHistory>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "IssueStatusHistories",
                MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Reason).HasMaxLength(IssueConsts.RejectionReasonMaxLength);

            b.HasIndex("IssueId");
        });

        builder.Entity<IssuePriorityHistory>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "IssuePriorityHistories",
                MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.HasIndex("IssueId");
        });
    }
}
