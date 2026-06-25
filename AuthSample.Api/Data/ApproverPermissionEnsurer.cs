using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Data;

/// <summary>
/// QLCC được phân công trên reporting line cần quyền phê duyệt mẫu NV / QL cấp trung (ApproverPermissions).
/// </summary>
public static class ApproverPermissionEnsurer
{
    public static void Ensure(ApplicationDbContext db)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var seniorManagerIds = db.ReportingLines.AsNoTracking()
            .Where(r => r.SeniorManagerId != null
                        && r.EffectiveFrom <= today
                        && (r.EffectiveTo == null || r.EffectiveTo >= today))
            .Select(r => r.SeniorManagerId!.Value)
            .Distinct()
            .ToList();

        var changed = false;
        foreach (var userId in seniorManagerIds)
            changed |= GrantMissingTemplateApprovals(db, userId);

        if (changed)
            db.SaveChanges();
    }

    public static void EnsureForSeniorManager(ApplicationDbContext db, int seniorManagerUserId)
    {
        if (GrantMissingTemplateApprovals(db, seniorManagerUserId))
            db.SaveChanges();
    }

    private static bool GrantMissingTemplateApprovals(ApplicationDbContext db, int seniorManagerUserId)
    {
        var templateIds = db.FormTemplates.AsNoTracking()
            .Where(t => t.RequiresSeniorMgr
                        && (t.TargetRole == RoleConstants.Employee
                            || t.TargetRole == RoleConstants.MiddleManager))
            .Select(t => t.Id)
            .ToList();

        var changed = false;
        foreach (var templateId in templateIds)
        {
            if (db.ApproverPermissions.Any(p => p.UserId == seniorManagerUserId && p.TemplateId == templateId))
                continue;

            db.ApproverPermissions.Add(new ApproverPermission
            {
                UserId = seniorManagerUserId,
                TemplateId = templateId,
                CanApprove = true,
                GrantedAt = DateTime.UtcNow
            });
            changed = true;
        }

        return changed;
    }
}
