<<<<<<< HEAD
# Hệ thống Đánh giá KPI (AuthSample)

Hệ thống đánh giá KPI nội bộ dành cho doanh nghiệp, được phát triển trên nền tảng **Blazor WebAssembly** (MudBlazor) và **ASP.NET Core API** (.NET 10), sử dụng cơ sở dữ liệu **SQL Server** và xác thực qua **JWT Token**.

Dự án hỗ trợ ba biểu mẫu đánh giá động tương ứng với ba đối tượng: **Nhân viên**, **Quản lý cấp trung (QLCT)**, và **Quản lý cấp cao (QLCC)**. Tích hợp quy trình duyệt đa bước linh hoạt, chấm điểm tự động theo tiêu chí, nhận xét tự do (freetext), phân công tuyến báo cáo quản lý (QLTT/QLCC), quản lý gán nhân sự (HR) và hệ thống báo cáo tổng hợp.

---

## 🚀 Tính năng nổi bật

### 1. Ba Biểu mẫu Đánh giá Động
Hệ thống tự động khởi tạo (seed) và đồng bộ cấu trúc biểu mẫu khi chạy ứng dụng:
*   **Phiếu Nhân viên**: Bao gồm các phần tự đánh giá, kê khai mục đích sử dụng kết quả (thưởng định kỳ, điều chỉnh lương, chấm dứt HĐLĐ...) và các tiêu chí chấm điểm hiệu quả công việc, kỹ năng, tuân thủ.
*   **Phiếu QL cấp trung**: Tập trung vào năng lực chuyên môn, kỹ năng quản lý và các tiêu chí vận hành phòng ban.
*   **Phiếu QL cấp cao**: Thiết kế chuyên biệt cho Ban Điều hành/HĐQT, tập trung vào hiệu quả kinh doanh hệ thống, năng lực lãnh đạo, phát triển đội ngũ và văn hóa doanh nghiệp.

### 2. Quy trình Duyệt và Chấp nhận linh hoạt (Workflow Steps)
*   **Quy trình 4 bước (Nhân viên)**: Nhân viên tự đánh giá ➔ Quản lý trực tiếp (QLTT) chấm điểm ➔ Nhân sự (HR) đánh giá ➔ Quản lý cấp cao (QLCC) phê duyệt.
*   **Quy trình 3 bước (QLCT)**: QLCT tự nhận xét/đánh giá ➔ Quản lý trực tiếp (QLTT) chấm điểm ➔ Quản lý cấp cao (QLCC) phê duyệt.
*   **Quy trình Đặc biệt (QLCC) - Tự động bỏ qua QLTT**:
    *   Đối với biểu mẫu QLCC, nếu nhân sự **không được phân công QLTT** (trực thuộc Ban điều hành hoặc HĐQT cấp cao nhất), hệ thống sẽ tự động bỏ qua (skipped) bước đánh giá của QLTT.
    *   Quy trình rút gọn: **Nhân sự tự đánh giá ➔ QLCC phê duyệt**.
    *   Khi bước QLTT bị bỏ qua, QLCC (người phê duyệt cuối) sẽ có quyền xem và chỉnh sửa trực tiếp điểm số tại cột của Quản lý trực tiếp, đồng thời hệ thống tự động kiểm tra tính đầy đủ và tính toán điểm tổng kết theo đúng phân cấp dữ liệu.

### 3. Phân công Tuyến Báo cáo (Reporting Lines & HR)
Hệ thống cung cấp giao diện quản lý phân công trực quan cho Admin và các cấp Quản lý:
*   **Phân công Nhân viên**: Gán QLTT & QLCC cho Nhân viên thường.
*   **Phân công QL cấp trung**: Gán QLTT & QLCC cho Quản lý cấp trung.
*   **Phân công QL cấp cao**: Gán QLTT & QLCC cho Quản lý cấp cao (chấp nhận trống QLTT).
*   **Phân công nhân sự HR**: Gán cán bộ HR phụ trách theo dõi và chấm điểm song song cho từng nhân viên.

---

## 🛠️ Cài đặt & Chạy ứng dụng dưới Local

### Yêu cầu hệ thống
*   [.NET 10 SDK](https://dotnet.microsoft.com/download)
*   SQL Server (LocalDB hoặc SQL Server instance)

### Hướng dẫn chạy nhanh

Mở **hai cửa sổ dòng lệnh (Terminal)** song song để khởi chạy cả Backend API và Frontend Blazor:

```powershell
# 1. Khởi chạy API Backend — Mặc định tại http://localhost:5002 (hoặc https://localhost:7002)
cd .\AuthSample.Api
dotnet watch run

# 2. Khởi chạy Blazor WASM Frontend — Mặc định tại http://localhost:5001 (hoặc https://localhost:7001)
cd .\AuthSample.Blazor
dotnet watch run
```

### Cấu hình chính

*   **Cơ sở dữ liệu**: Connection String được thiết lập tại file [appsettings.json](file:///d:/KPISystem_Hao/AuthSample.Api/appsettings.json) trong dự án API (`ConnectionStrings:DefaultConnection`).
*   **Database Seed tự động**: Khi ứng dụng API khởi động, class [DatabaseBootstrap.cs](file:///d:/KPISystem_Hao/AuthSample.Api/Data/DatabaseBootstrap.cs) sẽ tự động chạy lệnh Migration và thực hiện đồng bộ hóa toàn bộ dữ liệu mẫu (các Roles, biểu mẫu, tiêu chí đánh giá, danh sách phòng ban...).
*   **Địa chỉ API cho Client**: Được cấu hình tại file [appsettings.json](file:///d:/KPISystem_Hao/AuthSample.Blazor/wwwroot/appsettings.json) của dự án Blazor (`ApiBaseUrl`). Mặc định trỏ đến `http://localhost:5002/`.
*   **Tài khoản & Mật khẩu mặc định**: Các tài khoản mẫu (`admin`, `seniormanager`, `middlemanager`, `employee`, `hr`) đều sử dụng mật khẩu: `Password123!`

---

## 👥 Vai trò & Phân quyền (Roles)

| Role | Mô tả chức năng trong hệ thống |
| :--- | :--- |
| **Admin** | Quản trị viên toàn quyền: Quản lý người dùng, phòng ban, phân công tuyến báo cáo (QLTT/QLCC) và có quyền can thiệp vào tất cả các phiếu đánh giá kpi. |
| **HR** | Cán bộ nhân sự: Quản lý danh sách nhân viên được giao, thực hiện chấm điểm song song với QLTT (ở bước HR đánh giá), xem dashboard báo cáo và xuất báo cáo CSV. |
| **SeniorManager** | Quản lý cấp cao (QLCC): Phê duyệt kết quả đánh giá cuối cùng, thực hiện điều chỉnh điểm số, phân công QLTT cho các QL cấp trung cấp dưới của mình. |
| **MiddleManager** | Quản lý cấp trung (QLTT): Chấm điểm và nhận xét trực tiếp phiếu KPI của nhân viên cấp dưới, tạo phiếu đánh giá tự đánh giá của bản thân. |
| **Employee** | Nhân viên: Tự tạo phiếu đánh giá, kê khai mục đích sử dụng kết quả, tự chấm điểm nháp và trình duyệt lên cấp trên. |

---

## 📁 Cấu trúc Thư mục Dự án

```text
d:\KPISystem_Hao
├── AuthSample.Api/                       # Dự án API REST Backend (.NET 10)
│   ├── Controllers/                      # Các endpoint API RESTful
│   │   └── ReportingLinesController.cs   # API phân công và lấy tuyến báo cáo quản lý
│   ├── Data/                             # EF Core Context & Các Seed/Ensurer
│   │   ├── DatabaseBootstrap.cs          # Khởi động, di trú DB & kích hoạt ensurer
│   │   ├── FormTemplateNames.cs          # Định nghĩa hằng số tên các biểu mẫu
│   │   ├── SeniorManagerFormTemplateEnsurer.cs # Seed & đồng bộ biểu mẫu QL cấp cao
│   │   └── ...                           # Seed biểu mẫu Nhân viên, QL cấp trung
│   ├── Models/                           # Thực thể Database (Entities)
│   └── Services/                         # Tầng xử lý nghiệp vụ chính
│       ├── EvaluationService.cs          # Nghiệp vụ tạo phiếu & workflow
│       ├── EvaluationService.Queries.cs  # Nghiệp vụ truy vấn phiếu & validator
│       ├── EvaluationService.Scoring.cs  # Nghiệp vụ tính toán điểm & phê duyệt
│       └── ReportingLineService.cs       # Nghiệp vụ xử lý tuyến báo cáo quản lý
│
└── AuthSample.Blazor/                    # Dự án Web Frontend (Blazor WebAssembly)
    ├── Pages/                            # Các trang giao diện chính
    │   └── Admin/                        # Trang quản trị phân công quản lý
    │       ├── ManagerAssignment.razor   # Phân công cho Nhân viên thường
    │       ├── QlctManagerAssignment.razor # Phân công cho QL cấp trung
    │       └── QlccManagerAssignment.razor # Phân công cho QL cấp cao
    ├── Components/                       # Các component giao diện dùng chung
    │   └── Admin/
    │       └── QlccAssignmentPanel.razor # Bảng phân công chi tiết QL cấp cao
    ├── Helpers/                          # Tiện ích bổ trợ cho Client
    │   ├── EvaluationEditState.cs        # Quản lý trạng thái và quyền sửa các cột điểm
    │   ├── KpiEvaluationSubmitValidator.cs # Validator kiểm tra tính đầy đủ trước khi submit
    │   └── KpiEvaluationWorkflowHelper.cs  # Hỗ trợ logic kiểm tra điểm thiếu theo bước
    └── Services/                         # Client gọi API Backend
```

---

## 📑 Danh mục API Chính

| Nhóm | Phương thức & URL | Phân quyền | Mô tả chi tiết |
| :--- | :--- | :--- | :--- |
| **Xác thực** | `POST /api/auth/login` | *Ẩn danh* | Đăng nhập hệ thống, trả về Token JWT và danh sách Role. |
| **Đánh giá** | `GET /api/evaluations` | Đăng nhập | Lấy danh sách phiếu đánh giá liên quan đến user (tự tạo/chấm/phê duyệt). |
| | `POST /api/evaluations` | Employee/MiddleManager/SeniorManager | Tạo phiếu đánh giá KPI mới cho kỳ hiện tại. |
| | `PUT /api/evaluations/scores` | Đăng nhập | Lưu nháp điểm số tiêu chí của bước hiện tại. |
| | `PUT /api/evaluations/freetext` | Đăng nhập | Lưu nháp nội dung kê khai/nhận xét của bước hiện tại. |
| | `POST /api/evaluations/submit` | Đăng nhập | Trình duyệt phiếu đánh giá lên bước tiếp theo của quy trình. |
| | `POST /api/evaluations/reject` | MiddleManager/SeniorManager/HR | Từ chối phiếu và trả lại bước trước kèm theo lý do từ chối. |
| **Tuyến báo cáo** | `GET /api/reporting-lines/employees` | Admin/HR/QLTT/QLCC | Lấy danh sách phân công quản lý cấp nhân viên thường. |
| | `GET /api/reporting-lines/ql-cap-trung` | Admin/HR/QLTT/QLCC | Lấy danh sách phân công quản lý cấp trung (QLCT). |
| | `GET /api/reporting-lines/ql-cap-cao` | Admin/HR/QLTT/QLCC | Lấy danh sách phân công quản lý cấp cao (QLCC). |
| | `POST /api/reporting-lines/assign` | Admin | Thiết lập phân công QLTT và QLCC cho nhân sự cụ thể. |
| **Quản trị** | `GET /api/users` | Admin/HR | Danh sách người dùng hệ thống (có hỗ trợ phân trang). |
| | `GET /api/departments` | Admin | Quản lý cây phòng ban cấu trúc trong doanh nghiệp. |
| **Báo cáo HR** | `GET /api/hr/dashboard` | HR/Admin | Thống kê kết quả đánh giá KPI phục vụ phòng nhân sự. |
| | `GET /api/hr/dashboard/export` | HR/Admin | Xuất báo cáo tổng hợp kết quả KPI ra định dạng CSV (UTF-8 BOM). |

---

## ⚙️ Chi tiết Cơ chế Kỹ thuật Quan trọng

### 1. Cơ chế Tự động Bỏ qua Bước QLTT (QLTT Step Skipping)
Khi tiến hành tạo mới một phiếu đánh giá, phương thức `CreateEvaluationAsync` trong class [EvaluationService.cs](file:///d:/KPISystem_Hao/AuthSample.Api/Services/EvaluationService.cs) sẽ thực hiện kiểm tra thông tin phân công quản lý. 
*   Nếu người được đánh giá thuộc biểu mẫu **QL cấp cao** (`RequiresDirectMgr == false`) và không có thông tin cấu hình quản lý trực tiếp (`MiddleManagerId == null`), bước workflow dành cho `MiddleManager` sẽ tự động chuyển trạng thái sang `Skipped`.
*   Trạng thái hiện tại của phiếu sẽ đi thẳng từ bước **Tự đánh giá** lên bước **QLCC phê duyệt**.

> [!NOTE]
> Khi bước QLTT bị bỏ qua, quyền chấm điểm sẽ được dồn lên cho QLCC. Class [EvaluationEditState.cs](file:///d:/KPISystem_Hao/AuthSample.Blazor/Helpers/EvaluationEditState.cs) sẽ cho phép người phê duyệt thuộc vai trò `SeniorManager` trực tiếp chỉnh sửa các cột điểm tự đánh giá hoặc chấm điểm trên form của Middle Manager để tránh lỗi thiếu dữ liệu.

### 2. Logic Lưu nháp Điểm Tiêu chí Tự động
Để khắc phục lỗi mất dữ liệu điểm số khi người dùng bấm trực tiếp nút **Tính điểm tổng**, ứng dụng Blazor tự động thực hiện gọi API lưu nháp toàn bộ điểm tiêu chí hiện tại lên cơ sở dữ liệu trước khi tiến hành gửi yêu cầu tính toán và hiển thị điểm tổng kết cuối cùng.

### 3. Quy trình Từ chối và Lưu Lịch sử (Workflow Reject & Audit Logs)
*   Ở các bước đánh giá của cấp trên (`MiddleManager`, `HR`, `SeniorManager`), người chấm điểm có quyền từ chối phiếu để trả lại bước trước đó nếu thông tin kê khai hoặc điểm số chưa chính xác.
*   Khi từ chối, người chấm bắt buộc phải nhập lý do từ chối. Lý do này được lưu trữ tại trường `RejectReason` trong bảng `EvaluationSteps`.
*   Mọi thay đổi trạng thái, nộp bài hay từ chối đều được ghi nhận vào bảng `AuditLogs` giúp tạo nên một Timeline tiến trình hiển thị trực quan tại component giao diện của phiếu đánh giá.

---

## 🛠️ Hướng dẫn Xử lý Sự cố Thường gặp

| Triệu chứng lỗi | Nguyên nhân khả dĩ | Hướng dẫn khắc phục |
| :--- | :--- | :--- |
| **Lỗi EF Core khi khởi chạy API** | Truy vấn chứa `.Contains()` sử dụng tham số so sánh chuỗi trực tiếp (`StringComparison`) trên `IQueryable` không được SQL Server hỗ trợ. | Thực hiện load dữ liệu trung gian qua `.ToList()` hoặc `.AsEnumerable()` trước khi thực hiện so sánh chuỗi trên bộ nhớ client-side. |
| **Blazor không thể kết nối tới Backend** | Khác biệt cổng port cấu hình hoặc do chính sách chặn chia sẻ tài nguyên nguồn gốc (CORS). | 1. Kiểm tra lại cổng chạy API trong `launchSettings.json` và cập nhật biến `ApiBaseUrl` của Blazor.<br>2. Đảm bảo cấu hình `Cors:AllowedOrigins` trong `appsettings.json` của API chứa địa chỉ URL chính xác của Blazor (ví dụ: `http://localhost:5001`). |
| **Không tìm thấy file build output** | Cơ chế watch của dotnet bị gián đoạn dẫn đến file thực thi `.exe` bị khóa hoặc không được biên dịch lại. | Nhấn tổ hợp `Ctrl + C` để dừng tiến trình watch, sau đó chạy lệnh `dotnet build` thủ công và gõ `dotnet watch run` để chạy lại. |
| **Lỗi trùng lặp dữ liệu biểu mẫu khi khởi tạo** | Chạy các tệp seed cũ trên DB đã thay đổi cấu trúc bảng. | Hệ thống đã chuyển đổi sang cấu trúc các class `Ensurer` (ví dụ: [SeniorManagerFormTemplateEnsurer.cs](file:///d:/KPISystem_Hao/AuthSample.Api/Data/SeniorManagerFormTemplateEnsurer.cs)) có cơ chế tự động kiểm tra sự tồn tại (Id/Name) trước khi thêm mới hoặc cập nhật bản ghi cũ. |

=======
# KPISystem
>>>>>>> 4df1eb575fdab1cab487157090409485eb42b61a
