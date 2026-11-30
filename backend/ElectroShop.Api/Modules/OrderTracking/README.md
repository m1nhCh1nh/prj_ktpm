# TV4 - OrderTracking

Module vòng đời đơn hàng (State + Observer) theo AI_RULES.md và Shared/Contracts.
Code sử dụng .NET 10/EF Core/SQLite hiện có ở nhánh TV1, không thay đổi core, package hay migration.

## State Pattern

| Trạng thái hiện tại | Có thể chuyển tới | Khách có thể hủy |
| --- | --- | --- |
| Pending | Confirmed, Cancelled | Có |
| Confirmed | Shipping, Cancelled | Có |
| Shipping | Delivered | Không |
| Delivered | Không | Không |
| Cancelled | Không | Không |

- Mỗi trạng thái là một lớp triển khai IOrderState; OrderStateRegistry chọn trạng thái tương ứng.
- Tạo đơn Pending chỉ ghi thông tin và lịch sử, không đổi tồn kho.
- InventoryUpdateObserver là nơi duy nhất gọi IProductCommandService.AdjustStockAsync. Gộp số lượng theo ProductId; Pending -> Confirmed trừ kho, Confirmed -> Cancelled hoàn kho, Pending -> Cancelled không hoàn kho.
- OrderHistoryObserver ghi cả sự kiện tạo đơn và mỗi lần chuyển trạng thái thành công.
- Thay đổi trạng thái, kho và lịch sử được lưu trong một transaction; Status là concurrency token. TV5 cần dùng cùng scoped AppDbContext, không dùng transaction/DbContext độc lập, và trả false khi thiếu kho. Không tự điều chỉnh kho ở TV3.
- EmailNotificationObserver chạy sau commit. Nếu chưa cấu hình SMTP, observer chỉ ghi log; nếu SMTP lỗi, không rollback đơn đã commit. Đây là thông báo best-effort, chưa có retry/outbox.
- Chuông thông báo đọc lịch sử đã commit (30 thông báo gần nhất, theo JWT user). Đọc/chưa đọc được lưu theo tài khoản trong localStorage trình duyệt.
- Hủy đơn trong phạm vi TV4 không tự thực hiện hoàn tiền qua cổng thanh toán; phối hợp TV3 nếu nhóm triển khai nghiệp vụ hoàn tiền.

## REST API

Tất cả endpoint yêu cầu JWT. Lỗi truy cập đơn của tài khoản khác trả 404 (không tiết lộ đơn tồn tại); hủy sai luật trả 400 ProblemDetails.

| Method | Endpoint | Kết quả |
| --- | --- | --- |
| GET | /api/orders/my | ApiResponse<OrderSummaryDto[]> |
| GET | /api/orders/{id} | ApiResponse<OrderDetailDto> |
| PATCH | /api/orders/{id}/cancel | ApiResponse<bool> |
| GET | /api/orders/notifications | ApiResponse<OrderNotificationDto[]> |

Các DTO dùng JSON camelCase, trạng thái dạng string và allowedActions gồm "cancel" nếu được phép. Lịch sử chứa oldStatus, newStatus, note, changedAt. Chi tiết lưu snapshot tên sản phẩm, giá sau decorator, số lượng và dịch vụ bổ sung. Mọi truy vấn khách lấy UserId từ claim NameIdentifier.

## Bàn giao tích hợp (TV1 thực hiện vì file khóa)

1. Trong Program.cs thêm `using ElectroShop.Api.Modules.OrderTracking;` và thay `builder.Services.AddScoped<IOrderLifecycleService, FakeOrderLifecycleService>();` bằng `builder.Services.AddOrderTrackingModule();` (extension đăng ký real service, state, observer và query).
2. TV1 chạy tại root sau khi đồng bộ các module: `dotnet tool restore`, `dotnet ef migrations add AddOrderTracking --project backend/ElectroShop.Api`, rồi `dotnet ef database update --project backend/ElectroShop.Api`. AppDbContext đã dùng ApplyConfigurationsFromAssembly, nên tự nhận 3 entity configuration trong module. Không cần thêm DbSet vào file khóa. Trước khi tạo migration, API startup có thể báo pending model changes; không bỏ qua cảnh báo này.
3. TV1 thay route orders placeholder trong App.tsx bằng OrdersPage như hướng dẫn frontend. Có thể thêm link /orders và OrderNotificationBell vào MainLayout sau khi bỏ chuông trùng trong trang nếu muốn chỉ có một chuông.
4. TV3 gọi IOrderLifecycleService.CreatePendingOrderAsync với UserId từ JWT, giỏ hàng đã kiểm tra, giá server tính đúng thứ tự và tổng đã tính; không trừ kho. Nếu cần demo trước TV3, dùng OrderTrackingDataSeeder.SeedDemoAsync trong một scope dành riêng cho dữ liệu demo (không tự seed vào tài khoản thật).
5. TV5 gọi TransitionStateAsync từ endpoint admin-authorized. Trả ProblemDetails 400 khi false (hoặc 404 nếu admin đã kiểm tra không tồn tại); service chỉ cho Admin gọi qua HTTP. IProductCommandService thật phải được đăng ký thay fake và tham gia cùng transaction với AppDbContext của TV4. Khi fake còn được đăng ký, kho thật chưa được cập nhật.
6. TV1 có thể cấu hình SMTP bằng environment variables: OrderTracking__Smtp__Host, OrderTracking__Smtp__Port (587 mặc định), OrderTracking__Smtp__From, OrderTracking__Smtp__EnableSsl (true mặc định), OrderTracking__Smtp__Username, OrderTracking__Smtp__Password. Không commit credentials.

## Cấu hình Gmail SMTP (đã kiểm thử gửi email thật)

Dùng một tài khoản Gmail của dự án (hoặc tài khoản cá nhân để demo), bật xác minh hai bước và tạo App Password tại https://myaccount.google.com/apppasswords. Không dùng mật khẩu đăng nhập Gmail thông thường.

Trong PowerShell, từ repository root sau khi TV1 đã tích hợp DI và migration:

```powershell
cd backend/ElectroShop.Api
$email = Read-Host "Gmail gui thong bao"
$env:OrderTracking__Smtp__Host = "smtp.gmail.com"
$env:OrderTracking__Smtp__Port = "587"
$env:OrderTracking__Smtp__EnableSsl = "true"
$env:OrderTracking__Smtp__From = $email
$env:OrderTracking__Smtp__Username = $email
$secret = Read-Host "Google App Password" -AsSecureString
try {
    $env:OrderTracking__Smtp__Password = [System.Net.NetworkCredential]::new("", $secret).Password -replace '\s',''
    if ($env:OrderTracking__Smtp__Password.Length -ne 16) {
        throw "App Password must contain 16 characters."
    }
    dotnet run
} finally {
    Remove-Item Env:OrderTracking__Smtp__Password -ErrorAction SilentlyContinue
    $secret.Dispose()
}
```

- Chạy API trong cùng cửa sổ PowerShell; không đóng cửa sổ khi đang kiểm thử. Khởi động lại API sau khi đổi tài khoản hoặc App Password.
- Cổng 587 sử dụng STARTTLS qua SmtpClient hiện có; không cần package mới hay Mailpit.
- Người nhận là email của khách hàng trong database, không phải email cố định trong code. Chỉ thử gửi tới hộp thư được phép kiểm thử.
- Không lưu App Password vào source, appsettings, script, commit hoặc PR. Các biến trên chỉ tồn tại trong tiến trình PowerShell và các tiến trình con; khi dừng backend, script xóa biến chứa mật khẩu.
- Kiểm tra Inbox/Spam/Sent và log backend nếu chưa nhận thư. SMTP là best-effort sau commit: email lỗi không làm đơn hàng đã hủy quay về trạng thái trước đó.

## Kiểm thử tại local (không cần thay file khóa hoặc database của nhóm)

Tại repository root chạy:

```powershell
dotnet build backend/ElectroShop.sln
powershell -NoProfile -ExecutionPolicy Bypass -File backend/ElectroShop.Api/Modules/OrderTracking/Test-OrderTracking.ps1
cd frontend
npm.cmd ci
npm.cmd run build
npm.cmd run lint
```

Smoke test sử dụng SQLite in-memory, schema EnsureCreated trong test riêng, service giả lập TV5 cập nhật kho thật trong cùng DbContext. Kiểm tra DI, JWT claims, ownership, allowedActions, chuyển sai luật, rollback khi thiếu kho, trừ/hoàn kho đúng một lần, trạng thái kết thúc, lịch sử, notifications và HTTP 400/404 từ controller. Test không dùng DB sản xuất, không chạy migration, không gửi email. `OrderTrackingSmokeTest.cs.txt` là source test riêng được copy vào project tạm và xóa sau khi chạy, tránh thay đổi solution/csproj khóa.

### Kết quả demo tích hợp local (30/11/2026)

Bản demo dùng worktree và SQLite riêng, đã nối route, DI và service cập nhật kho mô phỏng TV5 (cùng scoped AppDbContext). Không đưa worktree demo, database hoặc thông tin tài khoản vào repository.

| Tình huống | Kết quả |
| --- | --- |
| Hủy đơn Pending (#6) trên website | PASS: Pending -> Cancelled; không hoàn kho |
| Hủy đơn Confirmed (#7) trên website | PASS: Confirmed -> Cancelled; hoàn 1 sản phẩm |
| InventoryUpdateObserver | PASS: tồn kho Laptop Gaming Demo từ 8 lên 9; database và GET /api/products/1 cùng xác nhận 9 |
| OrderHistoryObserver | PASS: database ghi đúng các lần chuyển trạng thái của cả hai đơn |
| EmailNotificationObserver với Gmail SMTP | PASS: người kiểm thử xác nhận nhận được email thật cho cả hai lần hủy |
| Smoke test độc lập | 33/33 PASS; kiểm thử cả rollback khi không đủ kho |

Sau tích hợp TV1/TV3/TV5, chạy lại luồng toàn hệ thống: đặt hàng qua Checkout -> GET my/detail -> Admin Confirmed -> kiểm tra kho -> khách Cancel (hoặc Admin Shipping -> Delivered) -> kiểm tra timeline, thông báo, quyền sở hữu và kho. Gmail SMTP đã kiểm thử trên hai sự kiện hủy trong demo; cần kiểm thử lại trên môi trường tích hợp chính thức và các trạng thái khác.
