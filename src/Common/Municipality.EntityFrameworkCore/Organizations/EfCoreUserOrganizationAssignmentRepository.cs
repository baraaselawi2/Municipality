using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Municipality.Organizations;

namespace Municipality.EntityFrameworkCore.Organizations;

public class EfCoreUserOrganizationAssignmentRepository
    : EfCoreRepository<MunicipalityDbContext, UserOrganizationAssignment, Guid>,
      IUserOrganizationAssignmentRepository
{
    public EfCoreUserOrganizationAssignmentRepository(IDbContextProvider<MunicipalityDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<UserOrganizationAssignment?> FindCurrentByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.UserId == userId && x.EndedAt == null)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<UserOrganizationAssignment>> GetPagedListByOrganizationIdAsync(
        Guid organizationId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .AsNoTracking()
            .Where(x => x.OrganizationId == organizationId && x.EndedAt == null)
            .OrderBy(x => x.AssignedAt)
            .ThenBy(x => x.Id)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountByOrganizationIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.OrganizationId == organizationId && x.EndedAt == null)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<UserOrganizationAssignment>> GetCurrentListByOrganizationIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        /* Only the recipient ids are read out of these rows, by the notification resolver, and the
         * paged list above is mapped straight to a DTO. FindCurrentByUserIdAsync stays tracked: a
         * manager ends the assignment it returns before inserting the next one. */
        return await (await GetDbSetAsync())
            .AsNoTracking()
            .Where(x => x.OrganizationId == organizationId && x.EndedAt == null)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
