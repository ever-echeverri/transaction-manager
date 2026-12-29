using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AntiFraud.Worker.Migrations;

/// <inheritdoc />
public partial class _20261229203703_InitialPostgres : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FraudAssessments",
            columns: table => new
            {
                TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                SourceAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EvaluatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FraudAssessments", x => x.TransactionId);
            });

        migrationBuilder.CreateIndex(
            name: "IX_FraudAssessments_SourceAccountId_OccurredAtUtc",
            table: "FraudAssessments",
            columns: new[] { "SourceAccountId", "OccurredAtUtc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "FraudAssessments");
    }
}
