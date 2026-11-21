using System.ComponentModel.DataAnnotations;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class SetIssuePriorityDto
{
    [EnumDataType(typeof(IssuePriority))]
    public IssuePriority Priority { get; set; }
}
