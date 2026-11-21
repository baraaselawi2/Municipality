using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Municipality.Issues;

namespace Municipality.EntityFrameworkCore.Issues;

/// <summary>
/// The write side of the issue aggregate: it loads the whole state machine so a transition can see its
/// own history, and it answers the one question the manager must ask the table rather than the entity.
/// Paged and filtered reads live in <see cref="EfCoreIssueQueryStore"/>.
/// </summary>
public class EfCoreIssueRepository
    : EfCoreRepository<MunicipalityDbContext, Issue, Guid>, IIssueRepository
{
    public EfCoreIssueRepository(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<Issue?> FindWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Include(x => x.Images)
            .Include(x => x.ResolutionAttempts)
            .ThenInclude(x => x.Attachments)
            .Include(x => x.TeamAssignments)
            .Include(x => x.StatusHistory)
            .Include(x => x.PriorityHistory)
            .Where(x => x.Id == id)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<bool> TrackingNumberExistsAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .AnyAsync(x => x.TrackingNumber == trackingNumber, GetCancellationToken(cancellationToken));
    }
}
