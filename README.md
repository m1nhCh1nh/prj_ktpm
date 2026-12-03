# ElectroShop

ASP.NET Core Web API (.NET 10), Entity Framework Core, SQLite, JWT và Swagger. Frontend dùng Vite + React Router, TypeScript và Tailwind CSS.

Giao diện admin tham khảo phong cách [Zenith Dashboard](https://zenith-shadcn.dashboardpack.com/dashboard): sidebar đậm có thu gọn/mobile, tông trung tính, thẻ thống kê, biểu đồ doanh thu/số đơn và phân bổ trạng thái. Phần giao diện được dựng bằng Tailwind trong repo, không có gói template thương mại được mua/cài.

Theo ảnh mẫu mới: giữ sidebar đen, dùng cam, xanh ngọc, xanh đậm và vàng cho thẻ thống kê/sparkline và biểu đồ. Form có validation từng trường và upload ảnh từ máy (JPG/PNG/WebP, tối đa 6 MB), xem trước, thay/bỏ ảnh. Backend giải mã ảnh, kiểm tra kích thước, xoay theo metadata, tối ưu tối đa 1600px thành WebP rồi tải lên Cloudinary. Không cần dán URL.

Đã crawl và nhập 300 sản phẩm/12 danh mục từ Xuân Vinh vào SQLite, tải local 624 ảnh sản phẩm và 6 assets. Dữ liệu JSON và báo cáo crawl trong `data/xuanvinh/` chỉ lưu local, được Git bỏ qua. Có thể tạo lại bằng `python scripts/crawl-xuanvinh.py --limit 300`, sau đó nhập bằng `python scripts/crawl-xuanvinh.py --import-only`. 3 sản phẩm demo scaffold đã được ngừng bán. Tồn kho không được tự tạo; dữ liệu nguồn bằng 0 cần được admin kiểm tra/cập nhật.

Ảnh crawl và ảnh upload cũ vẫn lưu tại `backend/ElectroShop.Api/wwwroot/media/uploads/`, được truy cập bằng `/media/uploads/<ten-file>`; các file này không được Git theo dõi. Ảnh tải lên mới qua form admin được lưu trên Cloudinary và SQLite giữ URL HTTPS của ảnh. Ảnh cũ không tự chuyển qua Cloudinary; cần tải lại nếu muốn chia sẻ chúng giữa các máy.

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

- Admin: http://127.0.0.1:5173/admin
- Cửa hàng: http://127.0.0.1:5173
- Swagger: http://localhost:5247/swagger
- Health: http://localhost:5247/health
- Tài khoản admin local: `admin@electroshop.local` / `Admin123!`.

Tài khoản admin chỉ được tạo lần đầu trong Development. Đổi `Admin__Email`/`Admin__Password` trong env không tự thay mật khẩu tài khoản đã tồn tại; dùng màn hình Tài khoản để sửa.

## Cấu hình môi trường

Đã tạo `.env` local và `.env.example` ở cả `backend/ElectroShop.Api/` và `frontend/`. Git bỏ qua `.env`; các script tự sao chép từ example khi file local chưa có.

Backend đọc `.env` trong thư mục API. Biến môi trường của tiến trình được ưu tiên hơn file. Để upload ảnh mới, tạo tài khoản Cloudinary rồi điền `Cloudinary__CloudName`, `Cloudinary__ApiKey` và `Cloudinary__ApiSecret` trong `backend/ElectroShop.Api/.env`; không commit các giá trị này. API trả URL HTTPS để các máy khác xem được ảnh. SQLite lưu ở `backend/ElectroShop.Api/App_Data/electroshop.db`; không cần MySQL hay tài khoản SQL. EF tự áp dụng migration khi khởi động. Frontend dùng `VITE_API_URL`; khởi động lại/build lại Vite khi đổi giá trị này.

Trên máy khác, cài .NET 10 SDK và Node.js 22.12 trở lên, sao chép các env example, chạy:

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

Đã merge toàn bộ nhánh hiện có trên GitHub vào `feature/tv5-admin`: `main`, TV1 catalog/auth, TV3 checkout và TV4 orders. TV2 chưa có nhánh triển khai nên Build PC vẫn là placeholder.

`Program.cs` đăng ký `AddOrderTrackingModule` trước `AddAdminModule`. Checkout tạo đơn Pending thật; `IAdminOrderQueryService` đọc cùng dữ liệu TV4 cho dashboard, quản lý đơn và báo cáo. Migration `AddOrderTracking` tạo Orders, OrderItems và OrderStatusHistories khi API khởi động. Không dùng dữ liệu đơn mẫu, kể cả khi `.env` cũ còn bật `Admin__UseDemoServices`.

Chỉ `InventoryUpdateObserver` của TV4 trừ kho khi Pending → Confirmed, hoàn kho khi Confirmed → Cancelled; Pending → Cancelled không thay đổi kho. Admin gọi lifecycle qua Shared.Contracts. SMTP mặc định không cấu hình, thông báo email chỉ ghi log; xem README module OrderTracking nếu muốn bật gửi mail.

TV3 tích hợp giỏ hàng, địa chỉ người nhận, voucher thật, chiến lược vận chuyển/giảm giá, VAT và thanh toán. VNPay/MoMo là giả lập. Khi bật SePay, checkout tạo VietQR; webhook xác nhận đơn tự động khi đúng tài khoản nhận, mã đơn và số tiền. Với tài khoản ảo, đặt `Payment__SePay__AccountNumber` là số tài khoản ngân hàng liên kết, `Payment__SePay__VirtualAccountNumber` là VA, và `Payment__VietQr__AccountNo` trùng VA. Nếu không dùng VA, để `VirtualAccountNumber` trống và để hai số tài khoản bằng nhau. Chạy `.\scripts\run-backend.ps1`; script tự khởi động Quick Tunnel và in URL webhook. Trong SePay, chọn sự kiện tiền vào, định dạng JSON và xác thực API Key. Script tạo `Payment__SePay__WebhookApiKey` ngẫu nhiên trong `.env` nếu chưa có; chỉ dùng giá trị này trong cấu hình API Key của SePay, không commit/chia sẻ. Quick Tunnel tạo URL mới mỗi lần chạy nên phải cập nhật URL trong SePay sau khi khởi động lại. Nếu SePay tắt, checkout giữ VietQR thủ công. TV3 tiêu thụ lượt voucher nguyên tử; TV2 cần cung cấp giá phụ phí dịch vụ đáng tin cậy khi được ghép.

## Kiểm tra

```powershell
dotnet build backend/ElectroShop.sln
dotnet test backend/ElectroShop.sln
cd frontend
npm run build
npm run typecheck
npm run lint
npm run test:validation
# Tại thư mục repo, sau khi API đã chạy:
python scripts/smoke-test.py
python scripts/test-catalog-assets.py
```

Script smoke dùng Python stdlib, kiểm tra 78 HTTP requests: phân quyền, CRUD, cache, validation chain, địa chỉ, checkout → đơn thật → admin duyệt → trừ kho → khách hủy → hoàn kho, thông báo và xuất Excel/PDF. Chỉ chạy trên database development dùng riêng cho kiểm thử; script tạo tài khoản, sản phẩm và đơn test. Có 32 unit tests backend cho checkout, pricing và payment; frontend có 18 validation assertions. Không có trình duyệt khả dụng trong phiên tích hợp để kiểm tra hiển thị/tương tác trực quan.

## Quy trình nhóm

Nhánh tích hợp: `feature/tv5-admin`. Frontend dùng Vite + React Router, routes tại `frontend/src/App.tsx`, UI admin tại `frontend/src/features/admin/`. Các nhánh nguồn vẫn giữ lịch sử Git qua merge commits. Không push trực tiếp main; xem `AI_RULES.md`.

Khi triển khai frontend tĩnh, cấu hình máy chủ fallback các URL ứng dụng về `index.html` để tải trực tiếp hoặc refresh `/admin/*`, `/products/:id`, `/orders`, `/checkout` hoạt động. `npm run preview` phục vụ bản build tại `http://127.0.0.1:4173`.
