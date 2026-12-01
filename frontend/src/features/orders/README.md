# TV4 - Orders

Giao diện React + TypeScript + Tailwind CSS tiếng Việt. Dùng shared apiClient, useAuth, ApiResponse, không thêm package.

- OrdersPage: lịch sử đơn hàng, bộ lọc trạng thái, chi tiết theo query string /orders?id=123, timeline, lịch sử chuyển trạng thái, danh sách sản phẩm và hóa đơn.
- Nút hủy dựa vào allowedActions của API, có xác nhận trước khi gọi PATCH; xử lý loading, lỗi, dữ liệu rỗng, phiên đăng nhập hết hạn.
- OrderNotificationBell: đọc /orders/notifications mỗi 30 giây, liên kết tới đơn tương ứng, trạng thái đã đọc theo tài khoản trong localStorage. Có sẵn để TV1 đặt vào MainLayout nếu muốn.
- ordersApi.ts: chỉ dùng shared apiClient; orderTypes.ts định nghĩa DTO tương ứng backend.

## Tích hợp root routes (TV1 thực hiện, không sửa file khóa của nhóm)

Trong App.tsx, thêm import:

```tsx
import { OrdersPage } from '@/features/orders/OrdersPage'
```

Thay đúng route placeholder hiện có bằng:

```tsx
<Route path="orders" element={<OrdersPage />} />
```

Giữ route trong MainLayout. Có thể thêm link tới /orders ở header, và nếu đặt OrderNotificationBell ở MainLayout thì bỏ chuông lặp trong OrdersPage khi phối hợp TV4.

Sau khi TV1 đăng ký DI và chạy migration, mở http://localhost:5173/orders. Đăng nhập bằng tài khoản có đơn hàng đã tạo qua Checkout để kiểm tra danh sách, chi tiết, timeline và hủy. Nếu chưa tích hợp checkout, dùng demo seeder theo README backend.

Kiểm tra build/lint tại frontend: `npm.cmd ci`, `npm.cmd run build`, `npm.cmd run lint`.
