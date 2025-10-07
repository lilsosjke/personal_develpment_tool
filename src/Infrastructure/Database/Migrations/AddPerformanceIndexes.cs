using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Database.Migrations;

/// <summary>
/// Migration to add performance-optimized indexes for assessment queries
/// </summary>
public partial class AddPerformanceIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Composite index for scoreboard queries (user + status + week)
        migrationBuilder.CreateIndex(
            name: "IX_WeeklyAssessments_UserId_Status_WeekStartDate",
            table: "weekly_assessments",
            columns: new[] { "user_id", "status", "week_start_date" });

        // Index for assessment history queries with pagination
        migrationBuilder.CreateIndex(
            name: "IX_WeeklyAssessments_UserId_WeekStartDate_Desc",
            table: "weekly_assessments",
            columns: new[] { "user_id", "week_start_date" },
            descending: new[] { false, true });

        // Index for active assessment queries
        migrationBuilder.CreateIndex(
            name: "IX_WeeklyAssessments_UserId_Status_CreatedAt",
            table: "weekly_assessments",
            columns: new[] { "user_id", "status", "created_at" });

        // Index for advice queries by user and status
        migrationBuilder.CreateIndex(
            name: "IX_GeneratedAdvice_Assessment_UserId_Status",
            table: "generated_advice",
            columns: new[] { "assessment_id", "status" });

        // Include index for advice with category filtering
        migrationBuilder.CreateIndex(
            name: "IX_GeneratedAdvice_Assessment_UserId_Status_Category_CreatedAt",
            table: "generated_advice",
            columns: new[] { "assessment_id", "status", "category", "created_at" });

        // Index for conversation messages ordering
        migrationBuilder.CreateIndex(
            name: "IX_ConversationMessages_AssessmentId_SequenceNumber",
            table: "conversation_messages",
            columns: new[] { "assessment_id", "sequence_number" });

        // Index for analysis queries
        migrationBuilder.CreateIndex(
            name: "IX_AssessmentAnalyses_AssessmentId_CreatedAt",
            table: "assessment_analyses",
            columns: new[] { "assessment_id", "created_at" });

        // Partial index for completed assessments only (PostgreSQL specific)
        migrationBuilder.Sql(@"
            CREATE INDEX CONCURRENTLY IF NOT EXISTS IX_WeeklyAssessments_Completed_UserId_WeekStartDate 
            ON weekly_assessments (user_id, week_start_date DESC) 
            WHERE status = 2;"); // AssessmentStatus.Completed = 2

        // Partial index for in-progress assessments (PostgreSQL specific)
        migrationBuilder.Sql(@"
            CREATE INDEX CONCURRENTLY IF NOT EXISTS IX_WeeklyAssessments_InProgress_UserId_CreatedAt 
            ON weekly_assessments (user_id, created_at DESC) 
            WHERE status = 1;"); // AssessmentStatus.InProgress = 1

        // Partial index for active advice (PostgreSQL specific)
        migrationBuilder.Sql(@"
            CREATE INDEX CONCURRENTLY IF NOT EXISTS IX_GeneratedAdvice_Active_Assessment_CreatedAt 
            ON generated_advice (assessment_id, created_at DESC) 
            WHERE status IN (0, 1);"); // AdviceStatus.Pending = 0, InProgress = 1
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Drop custom indexes
        migrationBuilder.Sql("DROP INDEX CONCURRENTLY IF EXISTS IX_WeeklyAssessments_Completed_UserId_WeekStartDate;");
        migrationBuilder.Sql("DROP INDEX CONCURRENTLY IF EXISTS IX_WeeklyAssessments_InProgress_UserId_CreatedAt;");
        migrationBuilder.Sql("DROP INDEX CONCURRENTLY IF EXISTS IX_GeneratedAdvice_Active_Assessment_CreatedAt;");

        // Drop standard indexes
        migrationBuilder.DropIndex(
            name: "IX_AssessmentAnalyses_AssessmentId_CreatedAt",
            table: "assessment_analyses");

        migrationBuilder.DropIndex(
            name: "IX_ConversationMessages_AssessmentId_SequenceNumber",
            table: "conversation_messages");

        migrationBuilder.DropIndex(
            name: "IX_GeneratedAdvice_Assessment_UserId_Status_Category_CreatedAt",
            table: "generated_advice");

        migrationBuilder.DropIndex(
            name: "IX_GeneratedAdvice_Assessment_UserId_Status",
            table: "generated_advice");

        migrationBuilder.DropIndex(
            name: "IX_WeeklyAssessments_UserId_Status_CreatedAt",
            table: "weekly_assessments");

        migrationBuilder.DropIndex(
            name: "IX_WeeklyAssessments_UserId_WeekStartDate_Desc",
            table: "weekly_assessments");

        migrationBuilder.DropIndex(
            name: "IX_WeeklyAssessments_UserId_Status_WeekStartDate",
            table: "weekly_assessments");
    }
}