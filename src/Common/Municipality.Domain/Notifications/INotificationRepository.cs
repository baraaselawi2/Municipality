using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Notifications;

public interface INotificationRepository : IRepository<InAppNotification, Guid>
{
    Task<long> GetCountAsync(
        Guid userId,
        bool? unreadOnly = null,
        CancellationToken cancellationToken = default);

    Task<List<InAppNotification>> GetPagedListAsync(
        Guid userId,
        bool? unreadOnly,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<int> MarkAllReadAsync(
        Guid userId,
        DateTime now,
        CancellationToken cancellationToken = default);
}
