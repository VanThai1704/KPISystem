using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AuthSample.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateToQuarterlyPeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "EvaluationPeriods",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "EndDate", "Name", "PeriodType" },
                values: new object[] { new DateOnly(2026, 3, 31), "Quý 1 năm 2026", "quarterly" });

            migrationBuilder.UpdateData(
                table: "EvaluationPeriods",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "EndDate", "Name", "PeriodType", "StartDate" },
                values: new object[] { new DateOnly(2026, 6, 30), "Quý 2 năm 2026", "quarterly", new DateOnly(2026, 4, 1) });

            migrationBuilder.InsertData(
                table: "EvaluationPeriods",
                columns: new[] { "Id", "EndDate", "Name", "PeriodType", "StartDate" },
                values: new object[,]
                {
                    { 3, new DateOnly(2026, 9, 30), "Quý 3 năm 2026", "quarterly", new DateOnly(2026, 7, 1) },
                    { 4, new DateOnly(2026, 12, 31), "Quý 4 năm 2026", "quarterly", new DateOnly(2026, 10, 1) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "EvaluationPeriods",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "EvaluationPeriods",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.UpdateData(
                table: "EvaluationPeriods",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "EndDate", "Name", "PeriodType" },
                values: new object[] { new DateOnly(2026, 6, 30), "Kỳ 6 tháng đầu 2026", "biannual" });

            migrationBuilder.UpdateData(
                table: "EvaluationPeriods",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "EndDate", "Name", "PeriodType", "StartDate" },
                values: new object[] { new DateOnly(2026, 12, 31), "Kỳ 6 tháng cuối 2026", "biannual", new DateOnly(2026, 7, 1) });
        }
    }
}
