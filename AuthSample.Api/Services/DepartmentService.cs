using AuthSample.Api.Data;
using AuthSample.Api.Models;
using AuthSample.Api.Controllers;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Services;

public sealed class DepartmentService : IDepartmentService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly KpiLookupCache _cache;

    public DepartmentService(ApplicationDbContext dbContext, KpiLookupCache cache)
    {
        _dbContext = dbContext;
        _cache = cache;
    }

    public async Task<IEnumerable<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Departments
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Name = d.Name,
                ParentId = d.ParentId,
                ParentName = d.Parent != null ? d.Parent.Name : null,
                ChildrenCount = d.Children.Count,
                UserCount = d.Users.Count,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<DepartmentDto?> GetDepartmentAsync(int id, CancellationToken cancellationToken)
    {
        var dept = await _dbContext.Departments
            .AsNoTracking()
            .Include(d => d.Parent)
            .Include(d => d.Children)
            .Include(d => d.Users)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (dept == null) return null;

        return new DepartmentDto
        {
            Id = dept.Id,
            Name = dept.Name,
            ParentId = dept.ParentId,
            ParentName = dept.Parent?.Name,
            ChildrenCount = dept.Children.Count,
            UserCount = dept.Users.Count,
            CreatedAt = dept.CreatedAt
        };
    }

    public async Task<(bool Success, string Message, int? DepartmentId)> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return (false, "Tên phòng ban không được để trống.", null);
        }

        var normalizedName = request.Name.Trim();
        var exists = await _dbContext.Departments.AnyAsync(d => d.Name == normalizedName, cancellationToken);
        if (exists)
        {
            return (false, $"Phòng ban '{request.Name}' đã tồn tại.", null);
        }

        if (request.ParentId.HasValue)
        {
            var parentExists = await _dbContext.Departments.AnyAsync(d => d.Id == request.ParentId, cancellationToken);
            if (!parentExists)
            {
                return (false, "Phòng ban cha không tồn tại.", null);
            }
        }

        var department = new Department
        {
            Name = normalizedName,
            ParentId = request.ParentId,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Departments.Add(department);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _cache.Remove(KpiLookupCache.DepartmentsAllKey);

        return (true, "Tạo phòng ban thành công.", department.Id);
    }

    public async Task<(bool Success, string Message)> UpdateDepartmentAsync(int id, UpdateDepartmentRequest request, CancellationToken cancellationToken)
    {
        var dept = await _dbContext.Departments.FindAsync(new object[] { id }, cancellationToken);
        if (dept == null) return (false, "Không tìm thấy phòng ban.");

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            var normalizedName = request.Name.Trim();
            var exists = await _dbContext.Departments.AnyAsync(d => d.Name == normalizedName && d.Id != id, cancellationToken);
            if (exists)
            {
                return (false, $"Phòng ban '{request.Name}' đã tồn tại.");
            }
            dept.Name = normalizedName;
        }

        if (request.ParentId.HasValue)
        {
            if (request.ParentId == id)
            {
                return (false, "Phòng ban không thể là cha của chính nó.");
            }
            var parentExists = await _dbContext.Departments.AnyAsync(d => d.Id == request.ParentId, cancellationToken);
            if (!parentExists)
            {
                return (false, "Phòng ban cha không tồn tại.");
            }
            dept.ParentId = request.ParentId;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        _cache.Remove(KpiLookupCache.DepartmentsAllKey);
        return (true, "Cập nhật phòng ban thành công.");
    }

    public async Task<(bool Success, string Message)> DeleteDepartmentAsync(int id, CancellationToken cancellationToken)
    {
        var dept = await _dbContext.Departments
            .Include(d => d.Children)
            .Include(d => d.Users)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (dept == null) return (false, "Không tìm thấy phòng ban.");

        if (dept.Children.Any())
        {
            return (false, "Không thể xóa phòng ban có chứa phòng ban con. Hãy xóa các phòng ban con trước.");
        }

        if (dept.Users.Any())
        {
            return (false, "Không thể xóa phòng ban đang có nhân viên. Hãy chuyển nhân viên sang phòng ban khác trước.");
        }

        _dbContext.Departments.Remove(dept);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _cache.Remove(KpiLookupCache.DepartmentsAllKey);

        return (true, "Xóa phòng ban thành công.");
    }
}
