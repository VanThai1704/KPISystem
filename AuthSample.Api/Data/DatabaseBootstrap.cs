using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Data;

public static class DatabaseBootstrap
{
    public static void Apply(ApplicationDbContext db)
    {
        db.Database.Migrate();
        FormTemplateSeedEnsurer.Ensure(db);
        EmployeeFormTemplateEnsurer.Ensure(db);
        MiddleManagerFormTemplateEnsurer.Ensure(db);
        SeniorManagerFormTemplateEnsurer.Ensure(db);
        EvaluationPurposeSectionEnsurer.Ensure(db);
        EvaluationPeriodBootstrap.Ensure(db);
        ApproverPermissionEnsurer.Ensure(db);
        EnsureRejectReasonColumn(db);
        EnableHrWorkflowReject(db);
        EnableQlttWorkflowReject(db);
        FixInvalidEffectiveDateRanges(db);
    }

    private static void EnsureRejectReasonColumn(ApplicationDbContext db)
    {
        db.Database.ExecuteSqlRaw("""
            IF NOT EXISTS (
                SELECT 1 FROM sys.columns
                WHERE object_id = OBJECT_ID(N'[EvaluationSteps]') AND name = N'RejectReason'
            )
            ALTER TABLE [EvaluationSteps] ADD [RejectReason] nvarchar(500) NULL;
            """);

        db.Database.ExecuteSqlRaw("""
            IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260525120000_AddEvaluationStepRejectReason')
            INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
            VALUES (N'20260525120000_AddEvaluationStepRejectReason', N'10.0.0');
            """);
    }

    private static void EnableHrWorkflowReject(ApplicationDbContext db)
    {
        db.Database.ExecuteSqlRaw(
            "UPDATE [WorkflowSteps] SET [CanReject] = 1 WHERE [Id] = 2 AND [AssignedRole] = N'HR'");
    }

    private static void EnableQlttWorkflowReject(ApplicationDbContext db)
    {
        db.Database.ExecuteSqlRaw("""
            UPDATE [WorkflowSteps]
            SET [CanReject] = 1
            WHERE [AssignedRole] = N'MiddleManager'
              AND [StepName] NOT LIKE N'%tự đánh giá%'
              AND [StepName] NOT LIKE N'%Nhân sự tự%';
            """);
    }

    private static void FixInvalidEffectiveDateRanges(ApplicationDbContext db)
    {
        db.Database.ExecuteSqlRaw(
            "UPDATE [ReportingLines] SET [EffectiveTo] = [EffectiveFrom] WHERE [EffectiveTo] < [EffectiveFrom]");
        db.Database.ExecuteSqlRaw(
            "UPDATE [HrAssignments] SET [EffectiveTo] = [EffectiveFrom] WHERE [EffectiveTo] < [EffectiveFrom]");
    }
}
