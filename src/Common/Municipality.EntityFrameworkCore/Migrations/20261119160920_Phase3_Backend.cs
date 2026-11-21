using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Municipality.Migrations
{
    /// <inheritdoc />
    public partial class Phase3_Backend : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "BoundaryMaxLatitude",
                table: "AppOrganizations",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "BoundaryMaxLongitude",
                table: "AppOrganizations",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "BoundaryMinLatitude",
                table: "AppOrganizations",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "BoundaryMinLongitude",
                table: "AppOrganizations",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BoundaryWkt",
                table: "AppOrganizations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppIssues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CitizenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MunicipalityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrentTeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrackingNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Location_Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Location_Longitude = table.Column<double>(type: "double precision", nullable: false),
                    Location_Address = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppIssues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppIssues_AppOrganizations_MunicipalityId",
                        column: x => x.MunicipalityId,
                        principalTable: "AppOrganizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AppNotifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    IssueId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SupportRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppNotifications", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppSupportRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IssueId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromOrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ToOrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IsOpen = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    RequestedSupport = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RespondedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSupportRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppSupportRequests_AppOrganizations_FromOrganizationId",
                        column: x => x.FromOrganizationId,
                        principalTable: "AppOrganizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppSupportRequests_AppOrganizations_ToOrganizationId",
                        column: x => x.ToOrganizationId,
                        principalTable: "AppOrganizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AppSubCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSubCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppSubCategories_AppCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "AppCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppIssueImages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IssueId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppIssueImages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppIssueImages_AppIssues_IssueId",
                        column: x => x.IssueId,
                        principalTable: "AppIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppIssuePriorityHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromPriority = table.Column<int>(type: "int", nullable: true),
                    ToPriority = table.Column<int>(type: "int", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IssueId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppIssuePriorityHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppIssuePriorityHistories_AppIssues_IssueId",
                        column: x => x.IssueId,
                        principalTable: "AppIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppIssueStatusHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromStatus = table.Column<int>(type: "int", nullable: true),
                    ToStatus = table.Column<int>(type: "int", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IssueId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppIssueStatusHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppIssueStatusHistories_AppIssues_IssueId",
                        column: x => x.IssueId,
                        principalTable: "AppIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppIssueTeamAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AssignedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IssueId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppIssueTeamAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppIssueTeamAssignments_AppIssues_IssueId",
                        column: x => x.IssueId,
                        principalTable: "AppIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppResolutionAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedBySupervisorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IssueId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppResolutionAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppResolutionAttempts_AppIssues_IssueId",
                        column: x => x.IssueId,
                        principalTable: "AppIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppResolutionAttachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    ResolutionAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppResolutionAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppResolutionAttachments_AppResolutionAttempts_ResolutionAttemptId",
                        column: x => x.ResolutionAttemptId,
                        principalTable: "AppResolutionAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppCategories_Name",
                table: "AppCategories",
                column: "Name",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_AppIssueImages_IssueId",
                table: "AppIssueImages",
                column: "IssueId");

            migrationBuilder.CreateIndex(
                name: "IX_AppIssuePriorityHistories_IssueId",
                table: "AppIssuePriorityHistories",
                column: "IssueId");

            migrationBuilder.CreateIndex(
                name: "IX_AppIssues_CategoryId",
                table: "AppIssues",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_AppIssues_CitizenId",
                table: "AppIssues",
                column: "CitizenId");

            migrationBuilder.CreateIndex(
                name: "IX_AppIssues_CurrentTeamId",
                table: "AppIssues",
                column: "CurrentTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_AppIssues_MunicipalityId_Status",
                table: "AppIssues",
                columns: new[] { "MunicipalityId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AppIssues_Priority_CreationTime",
                table: "AppIssues",
                columns: new[] { "Priority", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AppIssues_SubCategoryId",
                table: "AppIssues",
                column: "SubCategoryId");

            migrationBuilder.CreateIndex(
                name: "UX_AppIssues_TrackingNumber",
                table: "AppIssues",
                column: "TrackingNumber",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_AppIssueStatusHistories_IssueId",
                table: "AppIssueStatusHistories",
                column: "IssueId");

            migrationBuilder.CreateIndex(
                name: "IX_AppIssueTeamAssignments_IssueId",
                table: "AppIssueTeamAssignments",
                column: "IssueId");

            migrationBuilder.CreateIndex(
                name: "IX_AppIssueTeamAssignments_TeamId",
                table: "AppIssueTeamAssignments",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_AppNotifications_UserId_IsRead_CreationTime",
                table: "AppNotifications",
                columns: new[] { "UserId", "IsRead", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AppResolutionAttachments_ResolutionAttemptId",
                table: "AppResolutionAttachments",
                column: "ResolutionAttemptId");

            migrationBuilder.CreateIndex(
                name: "UX_AppResolutionAttempts_IssueId_Open",
                table: "AppResolutionAttempts",
                column: "IssueId",
                unique: true,
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_AppSubCategories_CategoryId",
                table: "AppSubCategories",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSubCategories_CategoryId_Name",
                table: "AppSubCategories",
                columns: new[] { "CategoryId", "Name" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_AppSupportRequests_FromOrganizationId",
                table: "AppSupportRequests",
                column: "FromOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSupportRequests_IssueId",
                table: "AppSupportRequests",
                column: "IssueId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSupportRequests_Status_Priority",
                table: "AppSupportRequests",
                columns: new[] { "Status", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_AppSupportRequests_ToOrganizationId",
                table: "AppSupportRequests",
                column: "ToOrganizationId");

            migrationBuilder.CreateIndex(
                name: "UX_AppSupportRequests_IssueId_FromId_Open",
                table: "AppSupportRequests",
                columns: new[] { "IssueId", "FromOrganizationId" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [IsOpen] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppIssueImages");

            migrationBuilder.DropTable(
                name: "AppIssuePriorityHistories");

            migrationBuilder.DropTable(
                name: "AppIssueStatusHistories");

            migrationBuilder.DropTable(
                name: "AppIssueTeamAssignments");

            migrationBuilder.DropTable(
                name: "AppNotifications");

            migrationBuilder.DropTable(
                name: "AppResolutionAttachments");

            migrationBuilder.DropTable(
                name: "AppSubCategories");

            migrationBuilder.DropTable(
                name: "AppSupportRequests");

            migrationBuilder.DropTable(
                name: "AppResolutionAttempts");

            migrationBuilder.DropTable(
                name: "AppCategories");

            migrationBuilder.DropTable(
                name: "AppIssues");

            migrationBuilder.DropColumn(
                name: "BoundaryMaxLatitude",
                table: "AppOrganizations");

            migrationBuilder.DropColumn(
                name: "BoundaryMaxLongitude",
                table: "AppOrganizations");

            migrationBuilder.DropColumn(
                name: "BoundaryMinLatitude",
                table: "AppOrganizations");

            migrationBuilder.DropColumn(
                name: "BoundaryMinLongitude",
                table: "AppOrganizations");

            migrationBuilder.DropColumn(
                name: "BoundaryWkt",
                table: "AppOrganizations");
        }
    }
}
