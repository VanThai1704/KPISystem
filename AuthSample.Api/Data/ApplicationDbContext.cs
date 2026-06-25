using AuthSample.Api.Models;
using AuthSample.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Data;

public sealed class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // --- Người dùng & Phân quyền ---
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<ReportingLine> ReportingLines => Set<ReportingLine>();
    public DbSet<ApproverPermission> ApproverPermissions => Set<ApproverPermission>();

    // --- Biểu mẫu động ---
    public DbSet<FormTemplate> FormTemplates => Set<FormTemplate>();
    public DbSet<FormSection> FormSections => Set<FormSection>();
    public DbSet<Criterion> Criteria => Set<Criterion>();
    public DbSet<FormField> FormFields => Set<FormField>();
    public DbSet<EvaluationFormFieldValue> EvaluationFormFieldValues => Set<EvaluationFormFieldValue>();

    // --- Đánh giá & Workflow ---
    public DbSet<EvaluationPeriod> EvaluationPeriods => Set<EvaluationPeriod>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<EvaluationStep> EvaluationSteps => Set<EvaluationStep>();
    public DbSet<CriteriaScore> CriteriaScores => Set<CriteriaScore>();
    public DbSet<WorkflowTemplate> WorkflowTemplates => Set<WorkflowTemplate>();
    public DbSet<WorkflowStep> WorkflowSteps => Set<WorkflowStep>();

    // --- Nhân sự & HR ---
    public DbSet<HrAssignment> HrAssignments => Set<HrAssignment>();

    // --- Lịch sử & Audit ---
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ============================
        //  1. Users
        // ============================
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Username).HasMaxLength(100).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
            entity.HasIndex(u => u.Username).IsUnique();
            entity.Property(u => u.FullName).HasMaxLength(150).HasDefaultValue("");
            entity.Property(u => u.EmployeeCode).HasMaxLength(20);
            entity.HasIndex(u => u.EmployeeCode).IsUnique().HasFilter("[EmployeeCode] IS NOT NULL");
            entity.Property(u => u.Email).HasMaxLength(200);
            entity.HasIndex(u => u.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            entity.Property(u => u.Title).HasMaxLength(100);

            entity.HasOne(u => u.Department)
                  .WithMany(d => d.Users)
                  .HasForeignKey(u => u.DepartmentId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(u => u.Roles)
                  .WithMany(r => r.Users)
                  .UsingEntity(j => j.ToTable("UserRoles"));
        });

        // ============================
        //  2. Roles
        // ============================
        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Name).HasMaxLength(50).IsRequired();
            entity.HasIndex(r => r.Name).IsUnique();
            entity.Property(r => r.Description).HasMaxLength(200);
        });

        // ============================
        //  3. Departments (self-ref)
        // ============================
        modelBuilder.Entity<Department>(entity =>
        {
            entity.ToTable("Departments");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Name).HasMaxLength(100).IsRequired();

            entity.HasOne(d => d.Parent)
                  .WithMany(d => d.Children)
                  .HasForeignKey(d => d.ParentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ============================
        //  4. ReportingLines (2 FK → Users)
        // ============================
        modelBuilder.Entity<ReportingLine>(entity =>
        {
            entity.ToTable("ReportingLines");
            entity.HasKey(r => r.Id);

            // Query phân công: WHERE EmployeeId = @id AND EffectiveFrom <= @today AND (EffectiveTo IS NULL OR EffectiveTo >= @today)
            entity.HasIndex(r => new { r.EmployeeId, r.EffectiveFrom, r.EffectiveTo });

            entity.HasOne(r => r.Employee)
                  .WithMany()
                  .HasForeignKey(r => r.EmployeeId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.MiddleManager)
                  .WithMany()
                  .HasForeignKey(r => r.MiddleManagerId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.SeniorManager)
                  .WithMany()
                  .HasForeignKey(r => r.SeniorManagerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ============================
        //  5. ApproverPermissions
        // ============================
        modelBuilder.Entity<ApproverPermission>(entity =>
        {
            entity.ToTable("ApproverPermissions");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.CanApprove).HasDefaultValue(true);

            entity.HasOne(a => a.User)
                  .WithMany()
                  .HasForeignKey(a => a.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Template)
                  .WithMany(t => t.ApproverPermissions)
                  .HasForeignKey(a => a.TemplateId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ============================
        //  6. WorkflowTemplates
        // ============================
        modelBuilder.Entity<WorkflowTemplate>(entity =>
        {
            entity.ToTable("WorkflowTemplates");
            entity.HasKey(w => w.Id);
            entity.Property(w => w.Name).HasMaxLength(150).IsRequired();
            entity.Property(w => w.TargetRole).HasMaxLength(50).IsRequired();
            entity.Property(w => w.TotalWeight).HasPrecision(5, 2).HasDefaultValue(100.00m);
            entity.Property(w => w.IsActive).HasDefaultValue(true);
        });

        // ============================
        //  7. WorkflowSteps
        // ============================
        modelBuilder.Entity<WorkflowStep>(entity =>
        {
            entity.ToTable("WorkflowSteps");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.StepName).HasMaxLength(100).IsRequired();
            entity.Property(s => s.AssignedRole).HasMaxLength(50).IsRequired();
            entity.Property(s => s.Weight).HasPrecision(5, 2);
            entity.Property(s => s.WeightNote).HasMaxLength(255);
            entity.Property(s => s.IsRequired).HasDefaultValue(true);

            entity.HasOne(s => s.Workflow)
                  .WithMany(w => w.Steps)
                  .HasForeignKey(s => s.WorkflowId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ============================
        //  8. FormTemplates
        // ============================
        modelBuilder.Entity<FormTemplate>(entity =>
        {
            entity.ToTable("FormTemplates");
            entity.HasKey(f => f.Id);
            entity.Property(f => f.Name).HasMaxLength(150).IsRequired();
            entity.Property(f => f.TargetRole).HasMaxLength(50).IsRequired();
            entity.Property(f => f.RequiresDirectMgr).HasDefaultValue(true);
            entity.Property(f => f.RequiresSeniorMgr).HasDefaultValue(true);
            entity.Property(f => f.IsActive).HasDefaultValue(true);

            entity.HasOne(f => f.Workflow)
                  .WithMany(w => w.FormTemplates)
                  .HasForeignKey(f => f.WorkflowId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ============================
        //  9. FormSections
        // ============================
        modelBuilder.Entity<FormSection>(entity =>
        {
            entity.ToTable("FormSections");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.SectionName).HasMaxLength(100).IsRequired();
            entity.Property(s => s.SectionType).HasMaxLength(20).IsRequired();
            entity.Property(s => s.EvaluatedBy).HasMaxLength(50).IsRequired();
            entity.Property(s => s.Weight).HasPrecision(5, 2);

            entity.HasOne(s => s.Template)
                  .WithMany(t => t.Sections)
                  .HasForeignKey(s => s.TemplateId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ============================
        // 10. Criteria
        // ============================
        modelBuilder.Entity<Criterion>(entity =>
        {
            entity.ToTable("Criteria");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasMaxLength(200).IsRequired();
            entity.Property(c => c.MaxScore).HasPrecision(5, 2);
            entity.Property(c => c.Weight).HasPrecision(5, 2);

            entity.HasOne(c => c.Section)
                  .WithMany(s => s.Criteria)
                  .HasForeignKey(c => c.SectionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ============================
        // 11. FormFields (self-ref)
        // ============================
        modelBuilder.Entity<FormField>(entity =>
        {
            entity.ToTable("FormFields");
            entity.HasKey(f => f.Id);
            entity.Property(f => f.Label).HasMaxLength(255).IsRequired();
            entity.Property(f => f.FieldType).HasMaxLength(50).IsRequired();
            entity.Property(f => f.AssignedRole).HasMaxLength(50).IsRequired();

            entity.HasOne(f => f.Section)
                  .WithMany(s => s.FormFields)
                  .HasForeignKey(f => f.SectionId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(f => f.ParentField)
                  .WithMany(f => f.ChildFields)
                  .HasForeignKey(f => f.ParentFieldId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ============================
        // 12. EvaluationPeriods
        // ============================
        modelBuilder.Entity<EvaluationPeriod>(entity =>
        {
            entity.ToTable("EvaluationPeriods");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.PeriodType).HasMaxLength(20).IsRequired();
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        // ============================
        // 13. Evaluations
        // ============================
        modelBuilder.Entity<Evaluation>(entity =>
        {
            entity.ToTable("Evaluations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.TotalScore).HasPrecision(6, 2);

            // Unique check khi tạo phiếu + query theo evaluatee
            entity.HasIndex(e => new { e.EvaluateeId, e.PeriodId, e.TemplateId }).IsUnique();
            // Lọc theo status (dùng ở danh sách, pending, ...)
            entity.HasIndex(e => e.Status);
            // Sắp xếp theo ngày tạo (pagination)
            entity.HasIndex(e => e.CreatedAt);

            entity.HasOne(e => e.Evaluatee)
                  .WithMany()
                  .HasForeignKey(e => e.EvaluateeId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Template)
                  .WithMany(t => t.Evaluations)
                  .HasForeignKey(e => e.TemplateId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Period)
                  .WithMany(p => p.Evaluations)
                  .HasForeignKey(e => e.PeriodId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ============================
        // 14. EvaluationSteps
        // ============================
        modelBuilder.Entity<EvaluationStep>(entity =>
        {
            entity.ToTable("EvaluationSteps");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.StepName).HasMaxLength(100).IsRequired();
            entity.Property(s => s.Status).HasMaxLength(30).IsRequired();
            entity.Property(s => s.RejectReason).HasMaxLength(500);

            entity.HasOne(s => s.Evaluation)
                  .WithMany(e => e.Steps)
                  .HasForeignKey(s => s.EvaluationId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.WorkflowStep)
                  .WithMany(ws => ws.EvaluationSteps)
                  .HasForeignKey(s => s.WorkflowStepId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.Assignee)
                  .WithMany()
                  .HasForeignKey(s => s.AssigneeId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ============================
        // 15. CriteriaScores
        // ============================
        modelBuilder.Entity<CriteriaScore>(entity =>
        {
            entity.ToTable("CriteriaScores");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Score).HasPrecision(5, 2);

            entity.HasOne(c => c.Evaluation)
                  .WithMany(e => e.CriteriaScores)
                  .HasForeignKey(c => c.EvaluationId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Step)
                  .WithMany(s => s.CriteriaScores)
                  .HasForeignKey(c => c.StepId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Criteria)
                  .WithMany(cr => cr.Scores)
                  .HasForeignKey(c => c.CriteriaId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EvaluationFormFieldValue>(entity =>
        {
            entity.ToTable("EvaluationFormFieldValues");
            entity.HasKey(v => v.Id);
            entity.Property(v => v.Value).HasColumnType("nvarchar(max)");
            entity.Property(v => v.UpdatedAt).IsRequired();
            entity.HasIndex(v => new { v.EvaluationId, v.FormFieldId }).IsUnique();

            entity.HasOne(v => v.Evaluation)
                  .WithMany(e => e.FormFieldValues)
                  .HasForeignKey(v => v.EvaluationId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(v => v.FormField)
                  .WithMany(f => f.Values)
                  .HasForeignKey(v => v.FormFieldId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ============================
        // 16. AuditLogs
        // ============================
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Action).HasMaxLength(100).IsRequired();

            // Load timeline: WHERE EvaluationId = @id ORDER BY CreatedAt
            entity.HasIndex(a => new { a.EvaluationId, a.CreatedAt });

            entity.HasOne(a => a.Evaluation)
                  .WithMany(e => e.AuditLogs)
                  .HasForeignKey(a => a.EvaluationId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.Actor)
                  .WithMany()
                  .HasForeignKey(a => a.ActorId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ============================
        // 17. HrAssignments (3 FK → Users)
        // ============================
        modelBuilder.Entity<HrAssignment>(entity =>
        {
            entity.ToTable("HrAssignments");
            entity.HasKey(h => h.Id);
            entity.Property(h => h.ScopeType).HasMaxLength(20).IsRequired();

            // Indexes to improve query performance
            entity.HasIndex(h => h.EmployeeId).HasFilter("[EmployeeId] IS NOT NULL");
            entity.HasIndex(h => h.HrUserId).HasFilter("[HrUserId] != 0");
            entity.HasIndex(h => h.ScopeType);
            entity.HasIndex(h => h.EffectiveTo).HasFilter("[EffectiveTo] IS NOT NULL");
            entity.HasIndex(h => new { h.EmployeeId, h.ScopeType, h.EffectiveTo });

            entity.HasOne(h => h.HrUser)
                  .WithMany()
                  .HasForeignKey(h => h.HrUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(h => h.Department)
                  .WithMany()
                  .HasForeignKey(h => h.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(h => h.Employee)
                  .WithMany()
                  .HasForeignKey(h => h.EmployeeId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(h => h.Template)
                  .WithMany()
                  .HasForeignKey(h => h.TemplateId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(h => h.Creator)
                  .WithMany()
                  .HasForeignKey(h => h.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ============================
        // Seed data — Roles
        // ============================
        modelBuilder.Entity<Role>().HasData(
            new Role { Id = 1, Name = RoleConstants.Admin, Description = "Quản trị viên hệ thống" },
            new Role { Id = 2, Name = RoleConstants.HR, Description = "Phòng Nhân sự" },
            new Role { Id = 3, Name = RoleConstants.SeniorManager, Description = "Quản lý cấp cao" },
            new Role { Id = 4, Name = RoleConstants.MiddleManager, Description = "Quản lý cấp trung" },
            new Role { Id = 5, Name = RoleConstants.Employee, Description = "Nhân viên" }
        );

        // ============================
        // Seed data — WorkflowTemplate
        // ============================
        modelBuilder.Entity<WorkflowTemplate>().HasData(
            new WorkflowTemplate
            {
                Id = 1,
                Name = "Quy trình đánh giá Nhân viên",
                Description = "Quy trình đánh giá KPI nhân viên: QLTT chấm điểm → HR đánh giá → QLCC phê duyệt",
                TargetRole = RoleConstants.Employee,
                TotalWeight = 100.00m,
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // ============================
        // Seed data — WorkflowSteps (3 bước, tổng = 100%)
        // ============================
        modelBuilder.Entity<WorkflowStep>().HasData(
            new WorkflowStep
            {
                Id = 4, WorkflowId = 1, StepOrder = 0,
                StepName = "Nhân viên tự đánh giá",
                StepDescription = "Nhân viên kê khai và tự chấm điểm",
                AssignedRole = RoleConstants.Employee, Weight = 0.00m,
                WeightNote = "Điểm tự đánh giá không tính vào trọng số",
                IsRequired = true, CanReject = false, DueDays = 3
            },
            new WorkflowStep
            {
                Id = 1, WorkflowId = 1, StepOrder = 1,
                StepName = "QLTT chấm điểm",
                StepDescription = "Quản lý trực tiếp chấm điểm và nhận xét",
                AssignedRole = RoleConstants.MiddleManager, Weight = 60.00m,
                WeightNote = "60% trọng số chính từ quản lý trực tiếp",
                IsRequired = true, CanReject = true, DueDays = 7
            },
            new WorkflowStep
            {
                Id = 2, WorkflowId = 1, StepOrder = 2,
                StepName = "HR đánh giá",
                StepDescription = "HR đánh giá soft skills, văn hóa doanh nghiệp và tính tuân thủ",
                AssignedRole = RoleConstants.HR, Weight = 15.00m,
                WeightNote = "15% từ góc nhìn HR (soft skills, văn hóa doanh nghiệp)",
                IsRequired = true, CanReject = true, DueDays = 5
            },
            new WorkflowStep
            {
                Id = 3, WorkflowId = 1, StepOrder = 3,
                StepName = "QLCC phê duyệt & điều chỉnh",
                StepDescription = "Quản lý cấp cao phê duyệt cuối cùng và điều chỉnh điểm nếu cần",
                AssignedRole = RoleConstants.SeniorManager, Weight = 25.00m,
                WeightNote = "25% quyết định chốt điểm cuối từ cấp cao",
                IsRequired = true, CanReject = true, DueDays = 5
            }
        );

        // ============================
        // Seed data — FormTemplate (Biểu mẫu NV)
        // ============================
        modelBuilder.Entity<FormTemplate>().HasData(
            new FormTemplate
            {
                Id = 1,
                Name = FormTemplateNames.NhanVien,
                TargetRole = RoleConstants.Employee,
                WorkflowId = 1,
                RequiresDirectMgr = true,
                RequiresHr = true,
                RequiresSeniorMgr = true,
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // ============================
        // Seed data — FormSections (3 section chấm điểm + 2 section freetext)
        // Tổng trọng số section chấm điểm = 100%
        // ============================
        modelBuilder.Entity<FormSection>().HasData(
            // Section 1: Hiệu quả công việc — 60%
            new FormSection
            {
                Id = 1, TemplateId = 1,
                SectionName = "1. Hiệu quả công việc",
                SectionType = "criteria",
                EvaluatedBy = RoleConstants.MiddleManager,
                Weight = 60.00m, DisplayOrder = 1
            },
            // Section 2: Kỹ năng, kiến thức — 25%
            new FormSection
            {
                Id = 2, TemplateId = 1,
                SectionName = "2. Kỹ năng, kiến thức",
                SectionType = "criteria",
                EvaluatedBy = RoleConstants.MiddleManager,
                Weight = 25.00m, DisplayOrder = 2
            },
            // Section 3: Tính tuân thủ và tham gia phong trào — 15%
            new FormSection
            {
                Id = 3, TemplateId = 1,
                SectionName = "3. Tính tuân thủ và tham gia phong trào",
                SectionType = "criteria",
                EvaluatedBy = RoleConstants.HR,
                Weight = 15.00m, DisplayOrder = 3
            },
            // Section 4: Nhân sự kê khai (freetext — NV tự điền)
            new FormSection
            {
                Id = 4, TemplateId = 1,
                SectionName = "4. Nhân sự kê khai",
                SectionType = "freetext",
                EvaluatedBy = RoleConstants.Employee,
                Weight = 0.00m, DisplayOrder = 4
            },
            // Section 5: Quản lý trực tiếp đánh giá (freetext — QLTT điền)
            new FormSection
            {
                Id = 5, TemplateId = 1,
                SectionName = "5. Quản lý trực tiếp đánh giá",
                SectionType = "freetext",
                EvaluatedBy = RoleConstants.MiddleManager,
                Weight = 0.00m, DisplayOrder = 5
            },
            // Section 6: Quản lý cấp cao đánh giá (freetext — QLCC điền)
            new FormSection
            {
                Id = 6, TemplateId = 1,
                SectionName = "6. Quản lý cấp cao đánh giá",
                SectionType = "freetext",
                EvaluatedBy = RoleConstants.SeniorManager,
                Weight = 0.00m, DisplayOrder = 6
            }
        );

        // ============================
        // Seed data — Criteria (tiêu chí chấm điểm)
        // ============================
        modelBuilder.Entity<Criterion>().HasData(
            // --- Section 1: Hiệu quả công việc (tổng weight = 100) ---
            new Criterion { Id = 1, SectionId = 1, Name = "Hoàn thành công việc trong các tháng", MaxScore = 100, Weight = 30.00m, DisplayOrder = 1 },
            new Criterion { Id = 2, SectionId = 1, Name = "Chất lượng, hiệu quả công việc, Kiểm soát công việc", MaxScore = 100, Weight = 30.00m, DisplayOrder = 2 },
            new Criterion { Id = 3, SectionId = 1, Name = "Thái độ và trách nhiệm", MaxScore = 100, Weight = 20.00m, DisplayOrder = 3 },
            new Criterion { Id = 4, SectionId = 1, Name = "Sáng tạo trong công việc", MaxScore = 100, Weight = 20.00m, DisplayOrder = 4 },

            // --- Section 2: Kỹ năng, kiến thức (tổng weight = 100) ---
            new Criterion { Id = 5, SectionId = 2, Name = "Kỹ năng làm việc nhóm", MaxScore = 100, Weight = 30.00m, DisplayOrder = 1 },
            new Criterion { Id = 6, SectionId = 2, Name = "Mức độ tương tác, phối hợp", MaxScore = 100, Weight = 30.00m, DisplayOrder = 2 },
            new Criterion { Id = 7, SectionId = 2, Name = "Kiến thức", MaxScore = 100, Weight = 20.00m, DisplayOrder = 3 },
            new Criterion { Id = 8, SectionId = 2, Name = "Kiểm soát công việc", MaxScore = 100, Weight = 20.00m, DisplayOrder = 4 },

            // --- Section 3: Tính tuân thủ (tổng weight = 100) ---
            new Criterion { Id = 9, SectionId = 3, Name = "Tuân thủ nội quy Công ty", MaxScore = 100, Weight = 70.00m, DisplayOrder = 1 },
            new Criterion { Id = 10, SectionId = 3, Name = "Mức độ tham gia các phong trào/tập thể", MaxScore = 100, Weight = 30.00m, DisplayOrder = 2 }
        );

        // ============================
        // Seed data — FormFields (section freetext: Nhân sự kê khai + QLTT đánh giá)
        // ============================
        modelBuilder.Entity<FormField>().HasData(
            new FormField { Id = 1, SectionId = 4, ParentFieldId = null, Label = "1. Những công việc đã đạt được (Nêu cụ thể các công việc)", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 1, IsRequired = true },
            new FormField { Id = 2, SectionId = 4, ParentFieldId = null, Label = "2. Những công việc chưa hoàn thành, nguyên nhân và cá nhân đề xuất giải pháp", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 2, IsRequired = true },
            new FormField { Id = 3, SectionId = 4, ParentFieldId = null, Label = "3. Kế hoạch triển khai công việc được giao trong thời gian tới", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 3, IsRequired = true },
            new FormField { Id = 4, SectionId = 4, ParentFieldId = null, Label = "4. Các sáng kiến/thành tích vượt trội (nếu có)", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 4, IsRequired = false },
            // Mục 5 (parent)
            new FormField { Id = 5, SectionId = 4, ParentFieldId = null, Label = "5. Các sai phạm/vi phạm trong quá trình thực hiện công việc (nếu có)", FieldType = "group", AssignedRole = RoleConstants.Employee, DisplayOrder = 5, IsRequired = false },
            // Mục 5 — con
            new FormField { Id = 6, SectionId = 4, ParentFieldId = 5, Label = "5.1 Các sai phạm/vi phạm", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 6, IsRequired = false },
            new FormField { Id = 7, SectionId = 4, ParentFieldId = 5, Label = "5.2 Nguyên nhân", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 7, IsRequired = false },
            new FormField { Id = 8, SectionId = 4, ParentFieldId = 5, Label = "5.3 Hậu quả/Thiệt hại (nếu có)", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 8, IsRequired = false },
            new FormField { Id = 9, SectionId = 4, ParentFieldId = 5, Label = "5.4 Giải pháp khắc phục", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 9, IsRequired = false },
            new FormField { Id = 10, SectionId = 4, ParentFieldId = 5, Label = "5.5 Đề xuất hình thức kỷ luật", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 10, IsRequired = false },
            // Mục 6 (parent)
            new FormField { Id = 11, SectionId = 4, ParentFieldId = null, Label = "6. Đánh giá kỹ năng/hiểu biết văn hóa", FieldType = "group", AssignedRole = RoleConstants.Employee, DisplayOrder = 11, IsRequired = false },
            // Mục 6 — con
            new FormField { Id = 12, SectionId = 4, ParentFieldId = 11, Label = "6.1 Văn hóa doanh nghiệp:", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 12, IsRequired = false },
            new FormField { Id = 13, SectionId = 4, ParentFieldId = 11, Label = "6.2 Kỹ năng mềm: Lãnh đạo, thuyết trình, lập kế hoạch…", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 13, IsRequired = false },
            new FormField { Id = 14, SectionId = 4, ParentFieldId = 11, Label = "6.3 Khác (nếu có):", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 14, IsRequired = false },
            // Mục 7 còn thiếu
            new FormField { Id = 15, SectionId = 4, ParentFieldId = null, Label = "7. Đề xuất, kiến nghị khác (nếu có)", FieldType = "textarea", AssignedRole = RoleConstants.Employee, DisplayOrder = 15, IsRequired = false },
            // Section 5: Quản lý trực tiếp đánh giá
            new FormField { Id = 16, SectionId = 5, ParentFieldId = null, Label = "1. Khả năng đảm nhận vị trí công việc", FieldType = "textarea", AssignedRole = RoleConstants.MiddleManager, DisplayOrder = 1, IsRequired = true },
            new FormField { Id = 17, SectionId = 5, ParentFieldId = null, Label = "2. Thái độ và trách nhiệm cá nhân đối với tổ chức", FieldType = "textarea", AssignedRole = RoleConstants.MiddleManager, DisplayOrder = 2, IsRequired = true },
            new FormField { Id = 18, SectionId = 5, ParentFieldId = null, Label = "3. Những mặt hạn chế cần khắc phục/điều chỉnh", FieldType = "textarea", AssignedRole = RoleConstants.MiddleManager, DisplayOrder = 3, IsRequired = true },
            new FormField { Id = 19, SectionId = 5, ParentFieldId = null, Label = "4. Ý kiến khác (nếu có) và Đề xuất", FieldType = "textarea", AssignedRole = RoleConstants.MiddleManager, DisplayOrder = 4, IsRequired = false },
            // Section 6: Quản lý cấp cao đánh giá
            new FormField { Id = 20, SectionId = 6, ParentFieldId = null, Label = "1. Đánh giá tổng thể về kết quả công việc", FieldType = "textarea", AssignedRole = RoleConstants.SeniorManager, DisplayOrder = 1, IsRequired = true },
            new FormField { Id = 21, SectionId = 6, ParentFieldId = null, Label = "2. Nhận xét về thái độ, tinh thần trách nhiệm", FieldType = "textarea", AssignedRole = RoleConstants.SeniorManager, DisplayOrder = 2, IsRequired = true },
            new FormField { Id = 22, SectionId = 6, ParentFieldId = null, Label = "3. Điều chỉnh / kiến nghị (nếu có)", FieldType = "textarea", AssignedRole = RoleConstants.SeniorManager, DisplayOrder = 3, IsRequired = false },
            new FormField { Id = 23, SectionId = 6, ParentFieldId = null, Label = "4. Quyết định phê duyệt cuối cùng", FieldType = "textarea", AssignedRole = RoleConstants.SeniorManager, DisplayOrder = 4, IsRequired = true }
        );

        // ============================
        // Seed data — EvaluationPeriod (Kỳ đánh giá mẫu)
        // ============================
        modelBuilder.Entity<EvaluationPeriod>().HasData(
            new EvaluationPeriod
            {
                Id = 1,
                Name = "Quý 1 năm 2026",
                PeriodType = "quarterly",
                StartDate = new DateOnly(2026, 1, 1),
                EndDate = new DateOnly(2026, 3, 31),
                IsActive = false
            },
            new EvaluationPeriod
            {
                Id = 2,
                Name = "Quý 2 năm 2026",
                PeriodType = "quarterly",
                StartDate = new DateOnly(2026, 4, 1),
                EndDate = new DateOnly(2026, 6, 30),
                IsActive = true // Currently Active
            },
            new EvaluationPeriod
            {
                Id = 3,
                Name = "Quý 3 năm 2026",
                PeriodType = "quarterly",
                StartDate = new DateOnly(2026, 7, 1),
                EndDate = new DateOnly(2026, 9, 30),
                IsActive = false
            },
            new EvaluationPeriod
            {
                Id = 4,
                Name = "Quý 4 năm 2026",
                PeriodType = "quarterly",
                StartDate = new DateOnly(2026, 10, 1),
                EndDate = new DateOnly(2026, 12, 31),
                IsActive = false
            }
        );
    }
}
