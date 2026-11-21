namespace Municipality;

public static class MunicipalityDomainErrorCodes
{
    /* Out-of-scope targets answer with the same code as genuinely missing ones, so an answer
     * never confirms that a record the caller may not see exists. */
    public const string RecordNotFound = "Municipality:RecordNotFound";

    public const string OrganizationMinistryMustNotHaveParent = "Municipality:OrganizationMinistryMustNotHaveParent";
    public const string OrganizationParentTypeMismatch = "Municipality:OrganizationParentTypeMismatch";
    public const string OrganizationParentInactive = "Municipality:OrganizationParentInactive";
    public const string OrganizationParentRequired = "Municipality:OrganizationParentRequired";
    public const string OrganizationParentCycle = "Municipality:OrganizationParentCycle";
    public const string OrganizationHasActiveChildren = "Municipality:OrganizationHasActiveChildren";
    public const string OrganizationHasActiveTeams = "Municipality:OrganizationHasActiveTeams";
    public const string OrganizationTypeChangeBlocked = "Municipality:OrganizationTypeChangeBlocked";

    public const string TeamNameAlreadyTaken = "Municipality:TeamNameAlreadyTaken";
    public const string TeamMunicipalityTypeMismatch = "Municipality:TeamMunicipalityTypeMismatch";
    public const string TeamMunicipalityInactive = "Municipality:TeamMunicipalityInactive";
    public const string TeamInactive = "Municipality:TeamInactive";
    public const string TeamMunicipalityMismatch = "Municipality:TeamMunicipalityMismatch";
    public const string EmployeeAlreadyAssignedToTeam = "Municipality:EmployeeAlreadyAssignedToTeam";
    public const string EmployeeNotAssignedToAnyTeam = "Municipality:EmployeeNotAssignedToAnyTeam";
    public const string EmployeeNotInTeam = "Municipality:EmployeeNotInTeam";
    public const string SupervisorAlreadyAssignedToTeam = "Municipality:SupervisorAlreadyAssignedToTeam";
    public const string SupervisorNotAssignedToTeam = "Municipality:SupervisorNotAssignedToTeam";

    public const string UserRoleOrganizationTypeMismatch = "Municipality:UserRoleOrganizationTypeMismatch";
    public const string UserRoleTeamRoleMismatch = "Municipality:UserRoleTeamRoleMismatch";
    public const string UserNotAssignedToOrganization = "Municipality:UserNotAssignedToOrganization";
    public const string AssignmentAlreadyEnded = "Municipality:AssignmentAlreadyEnded";

    public const string CategoryNameAlreadyTaken = "Municipality:CategoryNameAlreadyTaken";
    public const string SubCategoryNameAlreadyTaken = "Municipality:SubCategoryNameAlreadyTaken";

    public const string IssueCategoryInactive = "Municipality:IssueCategoryInactive";
    public const string IssueSubCategoryMismatch = "Municipality:IssueSubCategoryMismatch";
    public const string IssueCompleted = "Municipality:IssueCompleted";
    public const string IssuePriorityNotSet = "Municipality:IssuePriorityNotSet";
    public const string IssueNotPendingForAssignment = "Municipality:IssueNotPendingForAssignment";
    public const string IssueNotInProgressForReassignment = "Municipality:IssueNotInProgressForReassignment";
    public const string IssueNotInProgressForResolution = "Municipality:IssueNotInProgressForResolution";
    public const string IssueNotAwaitingVerification = "Municipality:IssueNotAwaitingVerification";
    public const string IssueResolutionAttemptOpen = "Municipality:IssueResolutionAttemptOpen";
    public const string IssueImageLimitExceeded = "Municipality:IssueImageLimitExceeded";
    public const string IssueFileNotAccepted = "Municipality:IssueFileNotAccepted";
    public const string IssueTrackingNumberCollision = "Municipality:IssueTrackingNumberCollision";
    public const string IssueTeamMismatch = "Municipality:IssueTeamMismatch";
    public const string IssueInactiveTeam = "Municipality:IssueInactiveTeam";

    public const string SupportRequestParentMismatch = "Municipality:SupportRequestParentMismatch";
    public const string SupportRequestAlreadyOpen = "Municipality:SupportRequestAlreadyOpen";
    public const string SupportRequestNotPending = "Municipality:SupportRequestNotPending";
    public const string SupportRequestNotAccepted = "Municipality:SupportRequestNotAccepted";
    public const string SupportRequestCompletedIssue = "Municipality:SupportRequestCompletedIssue";

    public const string BoundaryInvalid = "Municipality:BoundaryInvalid";
    public const string BoundaryOverlapsMunicipality = "Municipality:BoundaryOverlapsMunicipality";
    public const string BoundaryNotOnMunicipality = "Municipality:BoundaryNotOnMunicipality";
    public const string LocationOutsideAnyMunicipality = "Municipality:LocationOutsideAnyMunicipality";
}
