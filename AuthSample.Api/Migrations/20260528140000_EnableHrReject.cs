using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthSample.Api.Migrations;

/// <inheritdoc />
public partial class EnableHrReject : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "WorkflowSteps",
            keyColumn: "Id",
            keyValue: 2,
            column: "CanReject",
            value: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "WorkflowSteps",
            keyColumn: "Id",
            keyValue: 2,
            column: "CanReject",
            value: false);
    }
}
