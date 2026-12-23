using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CBESpeakerManager.Migrations
{
    /// <inheritdoc />
    public partial class ImportWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Bio",
                table: "Speakers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Speakers",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Speakers",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "SpeakerAliases",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateTable(
                name: "ImportAliasRules",
                columns: table => new
                {
                    NewNamePattern = table.Column<string>(type: "TEXT", nullable: false),
                    ExistingSpeakerId = table.Column<int>(type: "INTEGER", nullable: false),
                    ExistingSpeakerName = table.Column<string>(type: "TEXT", nullable: false),
                    ApplyToRestOfImport = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreateAlias = table.Column<bool>(type: "INTEGER", nullable: false),
                    AliasType = table.Column<string>(type: "TEXT", nullable: false),
                    Reason = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportAliasRules", x => x.NewNamePattern);
                });

            migrationBuilder.CreateTable(
                name: "ImportPreviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TotalSpeakers = table.Column<int>(type: "INTEGER", nullable: false),
                    HighConfidenceMatches = table.Column<int>(type: "INTEGER", nullable: false),
                    MediumConfidenceMatches = table.Column<int>(type: "INTEGER", nullable: false),
                    LowConfidenceMatches = table.Column<int>(type: "INTEGER", nullable: false),
                    NewSpeakers = table.Column<int>(type: "INTEGER", nullable: false),
                    SensitiveDataDetected = table.Column<int>(type: "INTEGER", nullable: false),
                    LogisticsLinesFiltered = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportPreviews", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImportSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", nullable: false),
                    FileSize = table.Column<long>(type: "INTEGER", nullable: false),
                    FileType = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImportDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Author = table.Column<string>(type: "TEXT", nullable: true),
                    PageCount = table.Column<int>(type: "INTEGER", nullable: true),
                    ExtractedText = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportDocuments_ImportSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "ImportSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ImportLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    EventType = table.Column<int>(type: "INTEGER", nullable: false),
                    Message = table.Column<string>(type: "TEXT", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportLogs_ImportSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "ImportSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ImportSpeakers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Affiliation = table.Column<string>(type: "TEXT", nullable: true),
                    Title = table.Column<string>(type: "TEXT", nullable: true),
                    Bio = table.Column<string>(type: "TEXT", nullable: true),
                    SourceLine = table.Column<string>(type: "TEXT", nullable: false),
                    Order = table.Column<int>(type: "INTEGER", nullable: false),
                    IsSelected = table.Column<bool>(type: "INTEGER", nullable: false),
                    ExistingSpeakerId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ExistingSpeakerName = table.Column<string>(type: "TEXT", nullable: true),
                    ConfidenceLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    MatchReason = table.Column<int>(type: "INTEGER", nullable: false),
                    ConfidenceScore = table.Column<double>(type: "REAL", nullable: false),
                    ConflictExplanation = table.Column<string>(type: "TEXT", nullable: true),
                    IsSensitiveData = table.Column<bool>(type: "INTEGER", nullable: false),
                    SensitiveDataType = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportSpeakers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportSpeakers_ImportSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "ImportSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ImportSpeakerPreview",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ImportSpeakerId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: true),
                    Affiliation = table.Column<string>(type: "TEXT", nullable: true),
                    Bio = table.Column<string>(type: "TEXT", nullable: true),
                    ConfidenceLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    ConfidenceScore = table.Column<double>(type: "REAL", nullable: false),
                    MatchReason = table.Column<int>(type: "INTEGER", nullable: true),
                    Explanation = table.Column<string>(type: "TEXT", nullable: true),
                    ExistingSpeakerId = table.Column<int>(type: "INTEGER", nullable: true),
                    ExistingSpeakerName = table.Column<string>(type: "TEXT", nullable: true),
                    ExistingSpeakerAffiliation = table.Column<string>(type: "TEXT", nullable: true),
                    SuggestedName = table.Column<string>(type: "TEXT", nullable: true),
                    HasSensitiveData = table.Column<bool>(type: "INTEGER", nullable: false),
                    SensitiveDataType = table.Column<string>(type: "TEXT", nullable: true),
                    IsLogisticsLine = table.Column<bool>(type: "INTEGER", nullable: false),
                    UserAction = table.Column<int>(type: "INTEGER", nullable: true),
                    TargetSpeakerId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ImportPreviewId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportSpeakerPreview", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportSpeakerPreview_ImportPreviews_ImportPreviewId",
                        column: x => x.ImportPreviewId,
                        principalTable: "ImportPreviews",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ImportSpeakerPreview_ImportSpeakers_ImportSpeakerId",
                        column: x => x.ImportSpeakerId,
                        principalTable: "ImportSpeakers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ImportDocuments_SessionId",
                table: "ImportDocuments",
                column: "SessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportLogs_SessionId",
                table: "ImportLogs",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportLogs_Timestamp",
                table: "ImportLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_ImportSpeakerPreview_ImportPreviewId",
                table: "ImportSpeakerPreview",
                column: "ImportPreviewId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportSpeakerPreview_ImportSpeakerId",
                table: "ImportSpeakerPreview",
                column: "ImportSpeakerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportSpeakers_SessionId",
                table: "ImportSpeakers",
                column: "SessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImportAliasRules");

            migrationBuilder.DropTable(
                name: "ImportDocuments");

            migrationBuilder.DropTable(
                name: "ImportLogs");

            migrationBuilder.DropTable(
                name: "ImportSpeakerPreview");

            migrationBuilder.DropTable(
                name: "ImportPreviews");

            migrationBuilder.DropTable(
                name: "ImportSpeakers");

            migrationBuilder.DropTable(
                name: "ImportSessions");

            migrationBuilder.DropColumn(
                name: "Bio",
                table: "Speakers");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Speakers");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Speakers");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "SpeakerAliases");
        }
    }
}
