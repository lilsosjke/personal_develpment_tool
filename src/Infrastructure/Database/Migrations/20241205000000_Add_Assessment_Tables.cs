using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Assessment_Tables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "weekly_assessments",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    week_start_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_weekly_assessments", x => x.id);
                    table.ForeignKey(
                        name: "fk_weekly_assessments_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_analyses",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    assessment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    mood_score = table.Column<decimal>(type: "numeric(3,1)", precision: 3, scale: 1, nullable: false),
                    confidence_level = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false),
                    extracted_themes = table.Column<string>(type: "jsonb", nullable: false),
                    challenges = table.Column<string>(type: "jsonb", nullable: false),
                    achievements = table.Column<string>(type: "jsonb", nullable: false),
                    sentiment = table.Column<string>(type: "jsonb", nullable: false),
                    analyzed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_assessment_analyses", x => x.id);
                    table.ForeignKey(
                        name: "fk_assessment_analyses_weekly_assessments_assessment_id",
                        column: x => x.assessment_id,
                        principalSchema: "public",
                        principalTable: "weekly_assessments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "conversation_messages",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    assessment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    content = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    question_category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    sequence_number = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_conversation_messages", x => x.id);
                    table.ForeignKey(
                        name: "fk_conversation_messages_weekly_assessments_assessment_id",
                        column: x => x.assessment_id,
                        principalSchema: "public",
                        principalTable: "weekly_assessments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "generated_advice",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    assessment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    category = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    actionable_task = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    task_due_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    generated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_generated_advice", x => x.id);
                    table.ForeignKey(
                        name: "fk_generated_advice_weekly_assessments_assessment_id",
                        column: x => x.assessment_id,
                        principalSchema: "public",
                        principalTable: "weekly_assessments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create indexes
            migrationBuilder.CreateIndex(
                name: "ix_weekly_assessments_user_id",
                schema: "public",
                table: "weekly_assessments",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_weekly_assessments_user_id_week_start_date",
                schema: "public",
                table: "weekly_assessments",
                columns: new[] { "user_id", "week_start_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_weekly_assessments_status",
                schema: "public",
                table: "weekly_assessments",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_weekly_assessments_created_at",
                schema: "public",
                table: "weekly_assessments",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_assessment_analyses_assessment_id",
                schema: "public",
                table: "assessment_analyses",
                column: "assessment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_assessment_analyses_mood_score",
                schema: "public",
                table: "assessment_analyses",
                column: "mood_score");

            migrationBuilder.CreateIndex(
                name: "ix_assessment_analyses_analyzed_at",
                schema: "public",
                table: "assessment_analyses",
                column: "analyzed_at");

            migrationBuilder.CreateIndex(
                name: "ix_conversation_messages_assessment_id",
                schema: "public",
                table: "conversation_messages",
                column: "assessment_id");

            migrationBuilder.CreateIndex(
                name: "ix_conversation_messages_assessment_id_sequence_number",
                schema: "public",
                table: "conversation_messages",
                columns: new[] { "assessment_id", "sequence_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_conversation_messages_type",
                schema: "public",
                table: "conversation_messages",
                column: "type");

            migrationBuilder.CreateIndex(
                name: "ix_conversation_messages_timestamp",
                schema: "public",
                table: "conversation_messages",
                column: "timestamp");

            migrationBuilder.CreateIndex(
                name: "ix_generated_advice_assessment_id",
                schema: "public",
                table: "generated_advice",
                column: "assessment_id");

            migrationBuilder.CreateIndex(
                name: "ix_generated_advice_status",
                schema: "public",
                table: "generated_advice",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_generated_advice_category",
                schema: "public",
                table: "generated_advice",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "ix_generated_advice_task_due_date",
                schema: "public",
                table: "generated_advice",
                column: "task_due_date");

            migrationBuilder.CreateIndex(
                name: "ix_generated_advice_generated_at",
                schema: "public",
                table: "generated_advice",
                column: "generated_at");

            migrationBuilder.CreateIndex(
                name: "ix_generated_advice_status_task_due_date",
                schema: "public",
                table: "generated_advice",
                columns: new[] { "status", "task_due_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_analyses",
                schema: "public");

            migrationBuilder.DropTable(
                name: "conversation_messages",
                schema: "public");

            migrationBuilder.DropTable(
                name: "generated_advice",
                schema: "public");

            migrationBuilder.DropTable(
                name: "weekly_assessments",
                schema: "public");
        }
    }
}