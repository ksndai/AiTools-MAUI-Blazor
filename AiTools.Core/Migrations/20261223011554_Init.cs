using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiTools.Core.Migrations;

/// <inheritdoc />
public partial class _20261223011554_Init : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AudioCaches",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                Duration = table.Column<TimeSpan>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AudioCaches", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Histories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: false),
                Content = table.Column<string>(type: "TEXT", nullable: false),
                Summary = table.Column<string>(type: "TEXT", nullable: false),
                CommentAnalysis = table.Column<string>(type: "TEXT", nullable: false),
                Page = table.Column<int>(type: "INTEGER", nullable: false),
                OriginalUrl = table.Column<string>(type: "TEXT", nullable: false),
                ContentPublishedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                YouTubeChannelName = table.Column<string>(type: "TEXT", nullable: true),
                YouTubeInputMethod = table.Column<int>(type: "INTEGER", nullable: true),
                YouTubeCommentOrder = table.Column<int>(type: "INTEGER", nullable: true),
                YahooCommentOrder = table.Column<int>(type: "INTEGER", nullable: true),
                GeminiTranscriptionMode = table.Column<int>(type: "INTEGER", nullable: true),
                Transcript = table.Column<string>(type: "TEXT", nullable: true),
                ModelName = table.Column<string>(type: "TEXT", nullable: true),
                ProviderType = table.Column<int>(type: "INTEGER", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Histories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AudioReferences",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                TaskType = table.Column<int>(type: "INTEGER", nullable: false),
                IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                AudioCacheId = table.Column<Guid>(type: "TEXT", nullable: false),
                HistoryId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AudioReferences", x => x.Id);
                table.ForeignKey(
                    name: "FK_AudioReferences_AudioCaches_AudioCacheId",
                    column: x => x.AudioCacheId,
                    principalTable: "AudioCaches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AudioReferences_Histories_HistoryId",
                    column: x => x.HistoryId,
                    principalTable: "Histories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Comments",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Text = table.Column<string>(type: "TEXT", nullable: false),
                UserType = table.Column<int>(type: "INTEGER", nullable: false),
                AuthorName = table.Column<string>(type: "TEXT", nullable: true),
                AuthorTitle = table.Column<string>(type: "TEXT", nullable: true),
                PostedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                ParentId = table.Column<int>(type: "INTEGER", nullable: true),
                LikeCount = table.Column<int>(type: "INTEGER", nullable: false),
                OrderIndex = table.Column<int>(type: "INTEGER", nullable: false),
                HistoryId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Comments", x => x.Id);
                table.ForeignKey(
                    name: "FK_Comments_Comments_ParentId",
                    column: x => x.ParentId,
                    principalTable: "Comments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Comments_Histories_HistoryId",
                    column: x => x.HistoryId,
                    principalTable: "Histories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "LlmExecutionLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                HistoryId = table.Column<Guid>(type: "TEXT", nullable: false),
                TaskType = table.Column<int>(type: "INTEGER", nullable: false),
                ProviderType = table.Column<int>(type: "INTEGER", nullable: true),
                ModelName = table.Column<string>(type: "TEXT", nullable: true),
                SystemPrompt = table.Column<string>(type: "TEXT", nullable: true),
                UserPrompt = table.Column<string>(type: "TEXT", nullable: false),
                OutputText = table.Column<string>(type: "TEXT", nullable: false),
                Thought = table.Column<string>(type: "TEXT", nullable: true),
                AttemptNumber = table.Column<int>(type: "INTEGER", nullable: true),
                MaxAttempts = table.Column<int>(type: "INTEGER", nullable: true),
                ElapsedMilliseconds = table.Column<long>(type: "INTEGER", nullable: true),
                ExecutedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                IsSuccess = table.Column<bool>(type: "INTEGER", nullable: false),
                ErrorMessage = table.Column<string>(type: "TEXT", nullable: true),
                RawRequestJson = table.Column<string>(type: "TEXT", nullable: true),
                RawResponseJson = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LlmExecutionLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_LlmExecutionLogs_Histories_HistoryId",
                    column: x => x.HistoryId,
                    principalTable: "Histories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PodcastDialogues",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Speaker = table.Column<int>(type: "INTEGER", nullable: false),
                Text = table.Column<string>(type: "TEXT", nullable: false),
                OrderIndex = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                HistoryId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PodcastDialogues", x => x.Id);
                table.ForeignKey(
                    name: "FK_PodcastDialogues_Histories_HistoryId",
                    column: x => x.HistoryId,
                    principalTable: "Histories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AudioCaches_CreatedAt",
            table: "AudioCaches",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_AudioReferences_AudioCacheId",
            table: "AudioReferences",
            column: "AudioCacheId");

        migrationBuilder.CreateIndex(
            name: "IX_AudioReferences_HistoryId_TaskType",
            table: "AudioReferences",
            columns: new[] { "HistoryId", "TaskType" });

        migrationBuilder.CreateIndex(
            name: "IX_Comments_HistoryId",
            table: "Comments",
            column: "HistoryId");

        migrationBuilder.CreateIndex(
            name: "IX_Comments_ParentId",
            table: "Comments",
            column: "ParentId");

        migrationBuilder.CreateIndex(
            name: "IX_Histories_CreatedAt",
            table: "Histories",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_LlmExecutionLogs_HistoryId_TaskType_ExecutedAt",
            table: "LlmExecutionLogs",
            columns: new[] { "HistoryId", "TaskType", "ExecutedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_PodcastDialogues_HistoryId_OrderIndex",
            table: "PodcastDialogues",
            columns: new[] { "HistoryId", "OrderIndex" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AudioReferences");

        migrationBuilder.DropTable(
            name: "Comments");

        migrationBuilder.DropTable(
            name: "LlmExecutionLogs");

        migrationBuilder.DropTable(
            name: "PodcastDialogues");

        migrationBuilder.DropTable(
            name: "AudioCaches");

        migrationBuilder.DropTable(
            name: "Histories");
    }
}
