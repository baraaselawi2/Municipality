using System.Threading.Tasks;

namespace Municipality.Data;

public interface IMunicipalityDbSchemaMigrator
{
    Task MigrateAsync();
}
