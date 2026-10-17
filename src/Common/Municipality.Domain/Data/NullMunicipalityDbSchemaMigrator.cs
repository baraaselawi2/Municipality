using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Municipality.Data;

/* This is used if database provider does't define
 * IMunicipalityDbSchemaMigrator implementation.
 */
public class NullMunicipalityDbSchemaMigrator : IMunicipalityDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
