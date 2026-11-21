using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Municipality.Admin.Reports;

public interface IReportsAppService : IApplicationService
{
    Task<IssueSummaryDto> GetIssueSummaryAsync(GetReportInput input);

    Task<SupportRequestSummaryDto> GetSupportRequestSummaryAsync(GetReportInput input);
}
