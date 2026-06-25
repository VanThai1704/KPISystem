using AuthSample.Blazor.Auth;
using AuthSample.Blazor.Helpers;
using AuthSample.Blazor.Models;
using AuthSample.Blazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor;

namespace AuthSample.Blazor.Components.Admin;

public abstract class ReportingLineAssignmentPanelLogic : ComponentBase
{
    [Inject] protected IReportingLineApiService ReportingLineService { get; set; } = null!;
    [Inject] protected IUserApiService UserApiService { get; set; } = null!;
    [Inject] protected ISnackbar Snackbar { get; set; } = null!;
    [Inject] protected AuthenticationStateProvider AuthStateProvider { get; set; } = null!;

    [Parameter] public string ListCardTitle { get; set; } = "Danh sách";
    [Parameter] public string CountLabel { get; set; } = "người";
    [Parameter] public string SearchPlaceholder { get; set; } = "Mã NV / họ tên / phòng ban";
    [Parameter] public string EmptyMessage { get; set; } = "Không có bản ghi phù hợp bộ lọc hiện tại.";

    protected abstract ReportingLineListKind ListKind { get; }

    protected bool IsQlctMode => ListKind == ReportingLineListKind.QlCapTrung;
    protected bool IsQlccMode => ListKind == ReportingLineListKind.QlCapCao;
    protected string ManagerFilterLabel => IsQlctMode ? "Trạng thái QLTT (người chấm)" : IsQlccMode ? "Trạng thái QLTT (nếu có)" : "Trạng thái QLTT";

    protected bool IsAdmin;
    protected bool CanEditAssignments => IsAdmin;
    protected bool IsLoading = true;

    protected string SearchString = "";
    protected string ManagerFilter = "all";
    protected string? DepartmentFilter;

    protected List<ReportingLineEmployeeDto> Employees = new();
    protected List<DepartmentDto> Departments = new();
    protected List<ManagerOptionDto> MiddleManagers = new();
    protected List<ManagerOptionDto> SeniorManagers = new();

    protected bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(SearchString)
        || !string.IsNullOrWhiteSpace(DepartmentFilter)
        || (IsAdmin && ManagerFilter != "all");

    protected IEnumerable<ReportingLineEmployeeDto> FilteredEmployees
    {
        get
        {
            var q = Employees.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(DepartmentFilter))
                q = q.Where(x => string.Equals(x.DepartmentName, DepartmentFilter, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(SearchString))
            {
                q = q.Where(x =>
                    (x.EmployeeCode ?? "").Contains(SearchString, StringComparison.OrdinalIgnoreCase)
                    || (x.EmployeeName ?? "").Contains(SearchString, StringComparison.OrdinalIgnoreCase)
                    || (x.DepartmentName ?? "").Contains(SearchString, StringComparison.OrdinalIgnoreCase)
                    || (x.Title ?? "").Contains(SearchString, StringComparison.OrdinalIgnoreCase));
            }
            return q;
        }
    }

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
        IsAdmin = KpiUserRoles.From(authState.User).IsAdmin;
        await LoadDataAsync(forceRefresh: false);
    }

    protected Task LoadDataAsync(bool forceRefresh) => forceRefresh ? ReloadAllAsync() : LoadDataCoreAsync();

    private Task<List<ReportingLineEmployeeDto>> FetchAssignmentsAsync(string scope, bool refresh)
    {
        if (IsQlccMode)
            return ReportingLineService.GetQlCapCaoAssignmentsAsync(scope, refresh);
        if (IsQlctMode)
            return ReportingLineService.GetQlCapTrungAssignmentsAsync(scope, refresh);
        return ReportingLineService.GetNhanVienAssignmentsAsync(scope, refresh);
    }

    private async Task ReloadAllAsync()
    {
        IsLoading = true;
        var warnings = new List<string>();
        try
        {
            var scope = IsAdmin ? ManagerFilter : "all";
            Employees = await KpiPageLoadHelper.TryLoadAsync(
                ListCardTitle,
                () => FetchAssignmentsAsync(scope, refresh: true),
                warnings) ?? new();
            KpiPageLoadHelper.ShowWarnings(Snackbar, warnings);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadDataCoreAsync()
    {
        IsLoading = true;
        var warnings = new List<string>();
        try
        {
            List<ReportingLineEmployeeDto>? empResult = null;
            List<DepartmentDto>? deptResult = null;
            List<ManagerOptionDto>? mmResult = null;
            List<ManagerOptionDto>? smResult = null;
            var scope = IsAdmin ? ManagerFilter : "all";

            var loaders = new List<Func<Task>>
            {
                async () => empResult = await KpiPageLoadHelper.TryLoadAsync(
                    ListCardTitle,
                    () => FetchAssignmentsAsync(scope, refresh: false),
                    warnings),
                async () => deptResult = await KpiPageLoadHelper.TryLoadAsync(
                    "phòng ban",
                    () => UserApiService.GetDepartmentsAsync(),
                    warnings)
            };

            if (IsAdmin)
            {
                loaders.Add(async () => mmResult = await KpiPageLoadHelper.TryLoadAsync(
                    "QLTT",
                    () => ReportingLineService.GetManagerOptionsAsync("MiddleManager"),
                    warnings));
                loaders.Add(async () => smResult = await KpiPageLoadHelper.TryLoadAsync(
                    "QLCC",
                    () => ReportingLineService.GetManagerOptionsAsync("SeniorManager"),
                    warnings));
            }

            await KpiPageLoadHelper.RunParallelLoadsAsync(loaders.ToArray());

            Employees = empResult ?? new();
            Departments = deptResult ?? new();
            if (!Departments.Any() && Employees.Any())
                Departments = KpiPageLoadHelper.BuildDepartmentsFromNames(Employees.Select(e => e.DepartmentName));

            if (IsAdmin)
            {
                MiddleManagers = mmResult ?? new();
                SeniorManagers = smResult ?? new();
            }

            KpiPageLoadHelper.ShowWarnings(Snackbar, warnings);
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected async Task OnManagerFilterChanged(string value)
    {
        ManagerFilter = value;
        await LoadEmployeesAsync();
    }

    protected async Task LoadEmployeesAsync()
    {
        var warnings = new List<string>();
        var scope = IsAdmin ? ManagerFilter : "all";
        Employees = await KpiPageLoadHelper.TryLoadAsync(
            ListCardTitle,
            () => FetchAssignmentsAsync(scope, refresh: false),
            warnings) ?? new();
        KpiPageLoadHelper.ShowWarnings(Snackbar, warnings);
        StateHasChanged();
    }

    protected void OnDepartmentFilterChanged(string? value)
    {
        DepartmentFilter = value;
        StateHasChanged();
    }

    protected async Task ClearFiltersAsync()
    {
        SearchString = "";
        DepartmentFilter = null;
        ManagerFilter = "all";
        await LoadDataAsync(forceRefresh: false);
    }

    protected Task AssignMiddleManagerAsync(int employeeId, int? middleManagerId)
    {
        var row = Employees.FirstOrDefault(e => e.EmployeeId == employeeId);
        return AssignManagerAsync(employeeId, middleManagerId, row?.SeniorManagerId);
    }

    protected Task AssignSeniorManagerAsync(int employeeId, int? seniorManagerId)
    {
        var row = Employees.FirstOrDefault(e => e.EmployeeId == employeeId);
        return AssignManagerAsync(employeeId, row?.MiddleManagerId, seniorManagerId);
    }

    private async Task AssignManagerAsync(int employeeId, int? middleManagerId, int? seniorManagerId)
    {
        if (!CanEditAssignments)
        {
            Snackbar.Add("Chỉ Admin mới được phân công.", Severity.Warning);
            return;
        }

        var request = new AssignManagerRequest
        {
            EmployeeId = employeeId,
            MiddleManagerId = middleManagerId,
            SeniorManagerId = seniorManagerId
        };

        try
        {
            var (success, msg) = await ReportingLineService.AssignManagerAsync(request);
            Snackbar.Add(msg, success ? Severity.Success : Severity.Error);
            if (success)
                await LoadEmployeesAsync();
        }
        catch (Exception ex)
        {
            Snackbar.Add("Lỗi hệ thống: " + ex.Message, Severity.Error);
            await LoadDataAsync(forceRefresh: false);
        }
    }

    protected bool HasFullAssignment(ReportingLineEmployeeDto row)
    {
        if (IsQlccMode)
            return row.SeniorManagerId is > 0;
        return row.MiddleManagerId is > 0 && row.SeniorManagerId is > 0;
    }

    protected static string FormatName(ManagerOptionDto m) =>
        FormatPersonDisplay(m.Name, m.EmployeeCode);

    protected static string FormatPersonDisplay(string? fullName, string? employeeCode)
    {
        var name = string.IsNullOrWhiteSpace(fullName) ? "—" : fullName.Trim();
        var code = employeeCode?.Trim();
        return string.IsNullOrWhiteSpace(code) ? name : $"{name} · {code}";
    }

    protected static string FormatManagerCell(string? name, int? managerId, List<ManagerOptionDto> options)
    {
        if (managerId is not > 0)
            return "— Chưa phân công —";

        if (!string.IsNullOrWhiteSpace(name) && name != "-")
            return name;

        var option = options.FirstOrDefault(m => m.Id == managerId.Value);
        return option == null ? $"User #{managerId}" : FormatPersonDisplay(option.Name, option.EmployeeCode);
    }

    protected bool IsEditDialogOpen;
    protected ReportingLineEmployeeDto? EditingEmployee;
    protected int? SelectedMiddleManagerId;
    protected int? SelectedSeniorManagerId;

    protected ManagerOptionDto? SelectedMiddleManager
    {
        get => MiddleManagers.FirstOrDefault(m => m.Id == SelectedMiddleManagerId);
        set => SelectedMiddleManagerId = value?.Id;
    }

    protected ManagerOptionDto? SelectedSeniorManager
    {
        get => SeniorManagers.FirstOrDefault(m => m.Id == SelectedSeniorManagerId);
        set => SelectedSeniorManagerId = value?.Id;
    }

    protected void OpenEditDialog(ReportingLineEmployeeDto emp)
    {
        EditingEmployee = emp;
        SelectedMiddleManagerId = emp.MiddleManagerId;
        SelectedSeniorManagerId = emp.SeniorManagerId;
        IsEditDialogOpen = true;
    }

    protected void CloseEditDialog()
    {
        IsEditDialogOpen = false;
        EditingEmployee = null;
    }

    protected async Task SaveEditDialogAsync()
    {
        if (EditingEmployee == null) return;

        IsEditDialogOpen = false;
        await AssignManagerAsync(EditingEmployee.EmployeeId, SelectedMiddleManagerId, SelectedSeniorManagerId);
        EditingEmployee = null;
    }

    protected Task<IEnumerable<ManagerOptionDto>> SearchMiddleManagersAsync(string value, CancellationToken cancellationToken)
    {
        IEnumerable<ManagerOptionDto> list = MiddleManagers;
        if (!string.IsNullOrWhiteSpace(value))
        {
            var isExactMatch = MiddleManagers.Any(m => string.Equals(FormatName(m), value, StringComparison.OrdinalIgnoreCase));
            if (!isExactMatch)
            {
                list = list.Where(m =>
                    (m.Name ?? "").Contains(value, StringComparison.OrdinalIgnoreCase)
                    || (m.EmployeeCode ?? "").Contains(value, StringComparison.OrdinalIgnoreCase));
            }
        }
        return Task.FromResult(list);
    }

    protected Task<IEnumerable<ManagerOptionDto>> SearchSeniorManagersAsync(string value, CancellationToken cancellationToken)
    {
        IEnumerable<ManagerOptionDto> list = SeniorManagers;
        if (!string.IsNullOrWhiteSpace(value))
        {
            var isExactMatch = SeniorManagers.Any(m => string.Equals(FormatName(m), value, StringComparison.OrdinalIgnoreCase));
            if (!isExactMatch)
            {
                list = list.Where(m =>
                    (m.Name ?? "").Contains(value, StringComparison.OrdinalIgnoreCase)
                    || (m.EmployeeCode ?? "").Contains(value, StringComparison.OrdinalIgnoreCase));
            }
        }
        return Task.FromResult(list);
    }

    protected string GetManagerOptionLabel(ManagerOptionDto? m)
    {
        if (m == null) return "";
        return FormatName(m);
    }
}

