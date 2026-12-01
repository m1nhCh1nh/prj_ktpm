# TV5 Admin

- `Validation/OrderValidationPipeline.cs`: Chain of Responsibility Auth → Stock → Voucher.
- `Reports/ReportExporterBase.cs`: Template Method xuất `.xlsx` và PDF (FetchData → Format → Export).
- `ProductCommandService.cs`: CRUD, ngừng bán, atomic stock adjustment và cache invalidation.
- `Data/AdminVoucher.cs`: EF configuration và kiểm tra voucher dùng SQLite.
- `AdminServiceExtensions.cs`: DI và tạo tài khoản admin trong Development.
- `Controllers/AdminController.cs` và `Controllers/AdminManagementController.cs` (ở thư mục Controllers của project): các API yêu cầu `[Authorize(Roles = "Admin")]`.

API chính: `/api/admin/dashboard`, `/products`, `/categories`, `/categories/manage`, `/orders`, `/users`, `/vouchers`, `/reports/export?format=excel|pdf`. Các resource hỗ trợ POST, PUT `/{id}`, DELETE `/{id}` theo nghiệp vụ. Chi tiết sản phẩm/đơn có GET `/{id}`. Đơn chuyển trạng thái qua PATCH `/orders/{id}/state` với `{targetState,note}`.

Contract ghép TV4/TV3 ở `Shared/Contracts/AdminContracts.cs`. `Development/DemoOrderServices.cs` chỉ đăng ký trong Development khi bật `Admin:UseDemoServices`; không điều chỉnh kho. Nhánh tích hợp đã đăng ký reader/lifecycle thật của TV4 trước Admin; dashboard, đơn hàng và báo cáo đọc dữ liệu thật. Các đăng ký demo/fallback dùng TryAdd nên không thay thế dịch vụ TV4. Không có implementation DDD hoặc Factory Method của TV2 trong module Admin.

Voucher CRUD/eligibility dùng SQLite thật; TV3 chịu trách nhiệm tiêu thụ lượt sử dụng và tính giảm giá trong checkout. `UsedCount` không được cho phép chỉnh qua API quản trị.
