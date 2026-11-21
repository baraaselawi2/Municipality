using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Municipality.Teams;

public class Team : FullAuditedAggregateRoot<Guid>
{
    public Guid MunicipalityId { get; private set; }

    public string Name { get; private set; }

    public bool IsActive { get; private set; }

    protected Team()
    {
        Name = string.Empty;
    }

    public Team(Guid id, Guid municipalityId, string name)
        : base(id)
    {
        MunicipalityId = municipalityId;
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            TeamConsts.NameMaxLength);

        IsActive = true;
    }

    public void ChangeName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            TeamConsts.NameMaxLength);
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void EnsureAcceptsAssignments()
    {
        if (!IsActive)
        {
            throw new UserFriendlyException(
                "A deactivated team cannot receive new members or supervisors.",
                MunicipalityDomainErrorCodes.TeamInactive);
        }
    }
}
