using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Municipality.Categories;

/// <summary>
/// A refinement of a <see cref="Category"/>. Separate aggregate on purpose: an issue stores both
/// foreign keys and a subcategory must keep pointing at a live category without the category
/// owning its children.
/// </summary>
public class SubCategory : FullAuditedAggregateRoot<Guid>
{
    public Guid CategoryId { get; private set; }

    public string Name { get; private set; }

    public bool IsActive { get; private set; }

    protected SubCategory()
    {
        Name = string.Empty;
    }

    public SubCategory(Guid id, Guid categoryId, string name)
        : base(id)
    {
        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException(
                "A subcategory requires a category.",
                nameof(categoryId));
        }

        CategoryId = categoryId;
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
