using System;

namespace Municipality.Admin.Reports;

public class GetReportInput
{
    public Guid? MunicipalityId { get; set; }

    public Guid? TeamId { get; set; }

    public DateTime? CreatedFrom { get; set; }

    public DateTime? CreatedTo { get; set; }
}
