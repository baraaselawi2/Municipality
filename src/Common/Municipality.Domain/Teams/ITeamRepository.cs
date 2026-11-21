using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Municipality.Teams;

public interface ITeamRepository : IRepository<Team, Guid>
{
    Task<Team?> FindByNameAsync(
        Guid municipalityId,
        string name,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveTeamAsync(
        Guid municipalityId,
        CancellationToken cancellationToken = default);

    Task<List<Team>> GetPagedListAsync(
        TeamListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(
        TeamListFilter filter,
        CancellationToken cancellationToken = default);
}
