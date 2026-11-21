using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Municipality.Notifications;

namespace Municipality.EntityFrameworkCore.Notifications;

public class EfCoreNotificationRepository
    : EfCoreRepository<MunicipalityDbContext, InAppNotification, Guid>, INotificationRepository
{
    public EfCoreNotificationRepository(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<long> GetCountAsync(
        Guid userId,
        bool? unreadOnly = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.UserId == userId)
            .WhereIf(unreadOnly == true, x => !x.IsRead)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<InAppNotification>> GetPagedListAsync(
        Guid userId,
        bool? unreadOnly,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .WhereIf(unreadOnly == true, x => !x.IsRead)
            .OrderByDescending(x => x.CreationTime)
            .ThenByDescending(x => x.Id)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> MarkAllReadAsync(
        Guid userId,
        DateTime now,
        CancellationToken cancellationToken = default)
    {
        var unread = await (await GetDbSetAsync())
            .Where(x => x.UserId == userId && !x.IsRead)
            .ToListAsync(GetCancellationToken(cancellationToken));

        foreach (var notification in unread)
        {
            notification.MarkRead(now);
        }

        if (unread.Count > 0)
        {
            await (await GetDbContextAsync()).SaveChangesAsync(GetCancellationToken(cancellationToken));
        }

        return unread.Count;
    }
}
