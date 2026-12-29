using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AntiFraud.Worker.Migrations;

/// <inheritdoc />
public partial class _20261229223253_AddTransferTypeToFraudAssessments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_FraudAssessments_SourceAccountId_OccurredAtUtc",
            table: "FraudAssessments");

        migrationBuilder.AddColumn<string>(
            name: "TransferType",
            table: "FraudAssessments",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Internal");

        migrationBuilder.CreateIndex(
            name: "IX_FraudAssessments_SourceAccountId_TransferType_OccurredAtUtc",
            table: "FraudAssessments",
            columns: new[] { "SourceAccountId", "TransferType", "OccurredAtUtc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_FraudAssessments_SourceAccountId_TransferType_OccurredAtUtc",
            table: "FraudAssessments");

        migrationBuilder.DropColumn(
            name: "TransferType",
            table: "FraudAssessments");

        migrationBuilder.CreateIndex(
            name: "IX_FraudAssessments_SourceAccountId_OccurredAtUtc",
            table: "FraudAssessments",
            columns: new[] { "SourceAccountId", "OccurredAtUtc" });
    }
}
