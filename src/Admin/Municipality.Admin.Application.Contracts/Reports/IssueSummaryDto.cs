using System.Collections.Generic;

namespace Municipality.Admin.Reports;

public class IssueSummaryDto
{
    public long Total { get; set; }

    public List<LabeledCountDto> ByStatus { get; set; } = new();

    public List<LabeledCountDto> ByPriority { get; set; } = new();

    public List<LabeledCountDto> ByCategory { get; set; } = new();

    public List<LabeledCountDto> ByTeam { get; set; } = new();

    public List<LabeledCountDto> ByMunicipality { get; set; } = new();

    public long Open { get; set; }

    public long Completed { get; set; }

    public long AwaitingVerification { get; set; }

    public long RejectedResolutions { get; set; }

    /// <summary>
    /// Mean minutes from report to completion, over completed issues only.
    /// </summary>
    public double? AverageProcessingMinutes { get; set; }

    /// <summary>
    /// Mean minutes from resolution submitted to verified, over verified attempts only.
    /// </summary>
    public double? AverageVerificationMinutes { get; set; }
}
