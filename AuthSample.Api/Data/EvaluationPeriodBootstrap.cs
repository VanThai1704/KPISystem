using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Data;

/// <summary>Đảm bảo có kỳ tháng/năm đang mở; chuẩn hóa PeriodType trong DB.</summary>
public static class EvaluationPeriodBootstrap
{
    public static void Ensure(ApplicationDbContext db)
    {
        NormalizePeriodTypes(db);

        var today = DateOnly.FromDateTime(DateTime.Today);
        EnsureMonthlyPeriod(db, today);
        EnsureYearlyPeriod(db, today);
    }

    private static void NormalizePeriodTypes(ApplicationDbContext db)
    {
        db.Database.ExecuteSqlRaw("""
            UPDATE [EvaluationPeriods]
            SET [PeriodType] = LOWER(LTRIM(RTRIM([PeriodType])))
            WHERE [PeriodType] IS NOT NULL;
            """);

        // Chuẩn hóa giá trị hay gặp khi nhập tay
        db.Database.ExecuteSqlRaw("""
            UPDATE [EvaluationPeriods] SET [PeriodType] = N'monthly'
            WHERE [PeriodType] IN (N'month', N'thang', N'tháng');
            UPDATE [EvaluationPeriods] SET [PeriodType] = N'yearly'
            WHERE [PeriodType] IN (N'year', N'nam', N'năm');
            UPDATE [EvaluationPeriods] SET [PeriodType] = N'quarterly'
            WHERE [PeriodType] IN (N'quarter', N'quy', N'quý');
            """);
    }

    private static void EnsureMonthlyPeriod(ApplicationDbContext db, DateOnly today)
    {
        var start = new DateOnly(today.Year, today.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var name = $"Tháng {today.Month}/{today.Year}";

        var existing = db.EvaluationPeriods
            .FirstOrDefault(p => p.PeriodType == "monthly" && p.StartDate == start && p.EndDate == end);

        if (existing != null)
        {
            if (!existing.IsActive)
            {
                existing.IsActive = true;
                db.SaveChanges();
            }
            return;
        }

        db.EvaluationPeriods.Add(new EvaluationPeriod
        {
            Name = name,
            PeriodType = "monthly",
            StartDate = start,
            EndDate = end,
            IsActive = true
        });
        db.SaveChanges();
    }

    private static void EnsureYearlyPeriod(ApplicationDbContext db, DateOnly today)
    {
        var start = new DateOnly(today.Year, 1, 1);
        var end = new DateOnly(today.Year, 12, 31);
        var name = $"Năm {today.Year}";

        var existing = db.EvaluationPeriods
            .FirstOrDefault(p => p.PeriodType == "yearly" && p.StartDate == start && p.EndDate == end);

        if (existing != null)
        {
            if (!existing.IsActive)
            {
                existing.IsActive = true;
                db.SaveChanges();
            }
            return;
        }

        db.EvaluationPeriods.Add(new EvaluationPeriod
        {
            Name = name,
            PeriodType = "yearly",
            StartDate = start,
            EndDate = end,
            IsActive = true
        });
        db.SaveChanges();
    }
}
