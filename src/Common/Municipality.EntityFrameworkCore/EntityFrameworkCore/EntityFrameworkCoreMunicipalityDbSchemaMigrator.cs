using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Municipality.Data;
using Volo.Abp.DependencyInjection;

namespace Municipality.EntityFrameworkCore;

public class EntityFrameworkCoreMunicipalityDbSchemaMigrator
    : IMunicipalityDbSchemaMigrator, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public EntityFrameworkCoreMunicipalityDbSchemaMigrator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task MigrateAsync()
    {
        /* We intentionally resolving the MunicipalityDbContext
         * from IServiceProvider (instead of directly injecting it)
         * to properly get the connection string of the current tenant in the
         * current scope.
         */

        await _serviceProvider
            .GetRequiredService<MunicipalityDbContext>()
            .Database
            .MigrateAsync();
    }
}
