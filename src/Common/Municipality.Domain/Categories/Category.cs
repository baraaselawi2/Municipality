using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Municipality.Categories;

/// <summary>
/// A global classification for issues. Categories are shared by every municipality and classify
/// issues; they never route them.
/// </summary>
public class Category : FullAuditedAggregateRoot<Guid>
{
    public string Name { get; private set; }

    public bool IsActive { get; private set; }

    protected Category()
    {
        Name = string.Empty;
    }

    public Category(Guid id, string name)
        : base(id)
    {
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            CategoryConsts.NameMaxLength);

        IsActive = true;
    }

    public void ChangeName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            CategoryConsts.NameMaxLength);
    }

    public void SetIsActive(bool isActive)
    {
        IsActive = isActive;
    }
}
