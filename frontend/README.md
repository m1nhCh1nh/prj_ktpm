# ElectroShop frontend

Next.js App Router + React + TypeScript + Tailwind CSS. Không dùng Vite hoặc thư viện UI khác.

```powershell
npm ci
# Sao chép .env.example thành .env nếu chưa có
npm run dev
```

Truy cập `http://127.0.0.1:3000/admin`. API mặc định `http://localhost:5247/api`, cấu hình bằng `NEXT_PUBLIC_API_URL` trong `.env`. Xem tài khoản development và cách chạy API tại README ở thư mục gốc.

```powershell
npm run build
npm run start
npm run typecheck
```

Routes: `src/app/`; UI admin: `src/features/admin/`; HTTP qua `src/shared/apiClient.ts`. AuthProvider gọi `/api/auth/me` để xác thực lại khi tải trang. API kiểm tra quyền Admin ở server; session hết hạn đưa về đăng nhập.

UI gồm Tổng quan, Sản phẩm, Danh mục, Đơn hàng, Tài khoản, Voucher và Báo cáo. Các route catalog/login/detail đã được chuyển sang Next.js; Build PC/Checkout/Orders khách hàng giữ placeholder chờ TV2/TV3/TV4.

Admin dùng phong cách Zenith với sidebar đậm thu gọn được, tìm nhanh trang, menu mobile, biểu đồ SVG dùng dữ liệu API và bảng quản lý. Biểu đồ ở `src/features/admin/charts.tsx`; không thêm thư viện UI hoặc chart.

Sidebar giữ màu đen theo yêu cầu; thống kê dùng cam/xanh ngọc/xanh đậm/vàng. `ProductImage` xử lý ảnh `/media/...` từ API và fallback local. Form sản phẩm có chọn file từ máy, validation ảnh 6 MB, preview sau upload và bỏ/đổi ảnh. Field errors ở từng ô nhập dùng `resourceValidation.ts`; chạy `npm run test:validation` để kiểm tra.
