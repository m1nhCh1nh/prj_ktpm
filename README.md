# ElectroShop

ASP.NET Core Web API (.NET 10), Entity Framework Core, SQLite, JWT và Swagger. Frontend dùng Next.js App Router, TypeScript và Tailwind CSS.

Giao diện admin tham khảo phong cách [Zenith Dashboard](https://zenith-shadcn.dashboardpack.com/dashboard): sidebar đậm có thu gọn/mobile, tông trung tính, thẻ thống kê, biểu đồ doanh thu/số đơn và phân bổ trạng thái. Phần giao diện được dựng bằng Tailwind trong repo, không có gói template thương mại được mua/cài.

Theo ảnh mẫu mới: giữ sidebar đen, dùng cam, xanh ngọc, xanh đậm và vàng cho thẻ thống kê/sparkline và biểu đồ. Form có validation từng trường và upload ảnh từ máy (JPG/PNG/WebP, tối đa 6 MB), xem trước, thay/bỏ ảnh. Backend giải mã ảnh, kiểm tra kích thước, xoay theo metadata, tối ưu tối đa 1600px và lưu WebP với tên mới. Không cần dán URL.

Đã crawl và nhập 300 sản phẩm/12 danh mục từ Xuân Vinh vào SQLite, tải local 624 ảnh sản phẩm và 6 assets. Dữ liệu JSON và báo cáo crawl trong `data/xuanvinh/` chỉ lưu local, được Git bỏ qua. Có thể tạo lại bằng `python scripts/crawl-xuanvinh.py --limit 300`, sau đó nhập bằng `python scripts/crawl-xuanvinh.py --import-only`. 3 sản phẩm demo scaffold đã được ngừng bán. Tồn kho không được tự tạo; dữ liệu nguồn bằng 0 cần được admin kiểm tra/cập nhật.

Tất cả ảnh crawl và ảnh upload thủ công đều lưu trực tiếp tại `backend/ElectroShop.Api/wwwroot/media/uploads/`, được truy cập bằng `/media/uploads/<ten-file>`. Đường dẫn trong SQLite và JSON đã được cập nhật theo cấu trúc này.

## Chạy trên máy hiện tại

Mở hai terminal PowerShell trong `G:\ktpm\prj_ktpm`:

```powershell
# Terminal 1: API (tự chọn SDK đã cài tại G:\ktpm\.dotnet)
.\scripts\run-backend.ps1
```

```powershell
# Terminal 2: frontend
.\scripts\run-frontend.ps1
```

- Admin: http://127.0.0.1:3000/admin
- Cửa hàng: http://127.0.0.1:3000
- Swagger: http://localhost:5247/swagger
- Health: http://localhost:5247/health
- Tài khoản admin local: `admin@electroshop.local` / `Admin123!`.

Tài khoản admin chỉ được tạo lần đầu trong Development. Đổi `Admin__Email`/`Admin__Password` trong env không tự thay mật khẩu tài khoản đã tồn tại; dùng màn hình Tài khoản để sửa.

## Cấu hình môi trường

Đã tạo `.env` local và `.env.example` ở cả `backend/ElectroShop.Api/` và `frontend/`. Git bỏ qua `.env`; các script tự sao chép từ example khi file local chưa có.

Backend đọc `.env` trong thư mục API. Biến môi trường của tiến trình được ưu tiên hơn file. SQLite lưu ở `backend/ElectroShop.Api/App_Data/electroshop.db`; không cần MySQL hay tài khoản SQL. EF tự áp dụng migration khi khởi động. Frontend dùng `NEXT_PUBLIC_API_URL`; khởi động lại/build lại Next.js khi đổi giá trị này.

Trên máy khác, cài .NET 10 SDK và Node.js 20.9 trở lên, sao chép các env example, chạy:

```powershell
dotnet run --project backend/ElectroShop.Api --launch-profile http
# Terminal khác
cd frontend
npm ci
npm run dev
```

## Chức năng quản trị

| Mục | Chức năng |
| --- | --- |
| Tổng quan | Lọc thời gian, doanh thu đơn đã giao, số đơn, đơn chờ duyệt, sản phẩm đang bán và cảnh báo tồn kho thấp |
| Sản phẩm | Tìm/lọc/phân trang, thêm/sửa đầy đủ, cập nhật giá/tồn kho, ngừng bán và mở bán lại |
| Danh mục | Thêm/sửa/xóa, chọn danh mục cha, chặn vòng lặp và chặn xóa khi còn sản phẩm/danh mục con |
| Tài khoản | Tạo/sửa, đổi mật khẩu/quyền, khóa/mở khóa; chặn tự khóa/hạ quyền tài khoản admin đang dùng |
| Voucher | Thêm/sửa/vô hiệu hóa, giảm phần trăm/số tiền, đơn tối thiểu, thời hạn và giới hạn lượt dùng |
| Đơn hàng | Tìm/lọc/phân trang, xem sản phẩm và lịch sử, chuyển theo allowedActions của dịch vụ vòng đời đơn |
| Báo cáo | Tải file Excel thật (.xlsx) và PDF qua Blob; lọc tối đa 366 ngày |

Sản phẩm, danh mục, tài khoản và voucher lưu thật trong SQLite. Xóa sản phẩm là ngừng bán; xóa tài khoản là khóa; xóa voucher là vô hiệu hóa. Có thể mở lại trong form sửa. Danh mục trống được xóa hẳn. API admin yêu cầu JWT có role Admin; backend kiểm tra lại tài khoản và quyền trên mỗi request.

## Design patterns và điểm ghép nhóm

- TV5 dùng Chain of Responsibility: `AuthCheckHandler → StockCheckHandler → VoucherCheckHandler`, cài `IOrderValidationPipeline`. Kiểm tra tồn kho cộng gộp các dòng trùng sản phẩm; voucher dùng giá lấy từ server.
- TV5 dùng Template Method: `ReportExporterBase` cố định `FetchData → Format → Export`, với `ExcelReportExporter` (ClosedXML) và `PdfReportExporter` (QuestPDF).
- `ProductCommandService` cài `IProductCommandService`. Thay đổi dữ liệu làm mới cache catalog; `AdjustStockAsync` cập nhật nguyên tử và chặn kho âm.
- Admin gọi `IOrderLifecycleService` và `IAdminOrderQueryService` qua Shared.Contracts, không tham chiếu implementation module khác.
- Đây là Modular Monolith theo tài liệu; chưa triển khai một mô hình DDD đầy đủ.

Nhánh TV1 đã được ghép để có Catalog/Auth/Core. TV2/TV3/TV4 chưa có implementation trong repo hiện tại. Development bật `Admin__UseDemoServices=true`: đơn hàng/doanh thu lấy dữ liệu mẫu được ghi rõ trên UI và file xuất; dữ liệu mẫu được lưu ở `App_Data/admin-demo-orders.json`. Chuyển đơn mẫu không trừ/hoàn kho.

Khi ghép TV4, đăng ký dịch vụ thật cho `IOrderLifecycleService` và `IAdminOrderQueryService` trước `AddAdminModule`, tắt demo. Chỉ `InventoryUpdateObserver` của TV4 gọi cập nhật kho. Ngoài Development, hệ thống không đăng ký dữ liệu mẫu; API đơn hàng/báo cáo trả 503 nếu chưa tích hợp TV4.

Voucher hiện có dữ liệu thật và kiểm tra điều kiện trong SQLite; việc tính giảm giá, tiêu thụ lượt dùng nguyên tử và đối soát thanh toán thuộc luồng checkout TV3. TV2 cần cung cấp giá dịch vụ bổ sung đáng tin cậy khi ghép điều kiện voucher; hiện pipeline tính điều kiện dựa trên giá sản phẩm gốc tại server. Module ProductBuilder sẽ cung cấp ProductFactory theo phân công TV2.

## Kiểm tra

```powershell
dotnet build backend/ElectroShop.sln
cd frontend
npm run build
npm run typecheck
npm run test:validation
# Tại thư mục repo, sau khi API đã chạy:
python scripts/smoke-test.py
python scripts/test-catalog-assets.py
```

Script smoke dùng Python stdlib, kiểm tra phân quyền, CRUD, cache, validation chain, danh mục, khóa tài khoản/token, voucher, chuyển trạng thái đơn mẫu và file xuất. Script tạo dữ liệu test local, ngừng bán sản phẩm test và cập nhật một trạng thái đơn mẫu; không chạy trên dữ liệu production. Đã kiểm tra 66 HTTP requests, dữ liệu biểu đồ, build backend/frontend và các route Next.js. PDF đã được render kiểm tra dấu tiếng Việt và bố cục. Phiên công cụ không có trình duyệt khả dụng để kiểm tra tương tác/hiển thị trực quan.

## Quy trình nhóm

Đang làm trên nhánh `feature/tv5-admin-nextjs`, chưa push. Frontend feature nằm tại `frontend/src/features/admin/`; routes tại `frontend/src/app/admin/`. Phần tích hợp được người dùng yêu cầu gồm Next.js, shared session/cache, cấu hình môi trường và migration AdminManagement (thêm Users.IsActive và Vouchers). Cần review các thay đổi core này khi ghép nhóm. Không push trực tiếp main; xem `AI_RULES.md`.
