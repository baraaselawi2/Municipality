using System.Collections.Generic;

namespace Municipality.Admin.Reports;

public class SupportRequestSummaryDto
{
    public long Total { get; set; }

    public List<LabeledCountDto> ByStatus { get; set; } = new();

    public List<LabeledCountDto> ByPriority { get; set; } = new();

    public List<LabeledCountDto> ByFromOrganization { get; set; } = new();

    public List<LabeledCountDto> ByToOrganization { get; set; } = new();
}
