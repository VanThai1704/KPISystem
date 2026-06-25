using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Data;

public static class EmployeeFormTemplateEnsurer
{
    public static void Ensure(ApplicationDbContext db)
    {
        var template = db.FormTemplates
            .FirstOrDefault(t => t.TargetRole == RoleConstants.Employee);

        if (template == null)
            return;

        if (string.Equals(template.Name, FormTemplateNames.NhanVien, StringComparison.Ordinal))
            return;

        template.Name = FormTemplateNames.NhanVien;
        db.SaveChanges();
    }
}
