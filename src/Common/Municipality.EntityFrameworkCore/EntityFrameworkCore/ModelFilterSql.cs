namespace Municipality.EntityFrameworkCore;

/// <summary>
/// The predicate text shared by the filtered indexes. SQL that both SQL Server and the in-memory
/// SQLite test provider accept.
/// </summary>
internal static class ModelFilterSql
{
    internal const string CurrentAssignment = "[EndedAt] IS NULL";
    internal const string NotDeleted = "[IsDeleted] = 0";

    /* ResolutionAttempt is a child Entity without soft delete, so its "open" filter is just the
     * status column. Submitted = 1. */
    internal const string OpenResolution = "[Status] = 1";

    /* SupportRequest is a FullAudited aggregate: a soft-deleted request must release its slot.
     * Pending = 1, Accepted = 2. */
    internal const string OpenSupportRequest = "[IsDeleted] = 0 AND [IsOpen] = 1";
}
