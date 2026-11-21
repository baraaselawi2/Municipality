using Municipality.Notifications;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Municipality.EntityFrameworkCore;

internal static class NotificationModelConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<InAppNotification>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "Notifications", MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Message).IsRequired().HasMaxLength(NotificationConsts.MessageMaxLength);

            /* The only two reads: "my list newest first" and "how many are unread". */
            b.HasIndex(x => new { x.UserId, x.IsRead, x.CreationTime });
        });
    }
}
