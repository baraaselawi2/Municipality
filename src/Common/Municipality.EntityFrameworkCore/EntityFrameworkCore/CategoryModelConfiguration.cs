using Municipality.Categories;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Municipality.EntityFrameworkCore;

internal static class CategoryModelConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<Category>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "Categories", MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(CategoryConsts.NameMaxLength);

            b.HasIndex(x => x.Name)
                .IsUnique()
                .HasFilter(ModelFilterSql.NotDeleted);
        });

        builder.Entity<SubCategory>(b =>
        {
            b.ToTable(MunicipalityConsts.DbTablePrefix + "SubCategories", MunicipalityConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(CategoryConsts.NameMaxLength);

            b.HasIndex(x => new { x.CategoryId, x.Name })
                .IsUnique()
                .HasFilter(ModelFilterSql.NotDeleted);

            b.HasIndex(x => x.CategoryId);

            /* A category may only be hard-removed together with its children (the manager does
             * that atomically); an orphan is impossible by construction. */
            b.HasOne<Category>()
                .WithMany(navigationExpression: null)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
