# ElectroShop frontend

Vite + React + React Router + TypeScript + Tailwind CSS, đồng bộ với nhánh TV1/TV4.

```powershell
npm ci
Copy-Item .env.example .env # Chỉ khi chưa có .env
npm run dev
```

Cửa hàng: `http://127.0.0.1:5173`; admin: `http://127.0.0.1:5173/admin`. API mặc định `http://localhost:5247/api`, cấu hình bằng `VITE_API_URL` trong `.env`. Khởi động lại dev server hoặc build lại khi đổi biến môi trường. Chỉ các biến `VITE_` công khai mới được đưa vào frontend; không lưu secret ở đây.

```powershell
npm run build
npm run typecheck
npm run lint
npm run test:validation
npm run preview
```

`npm run preview`/`npm start` phục vụ `dist/` tại `http://127.0.0.1:4173`. Máy chủ triển khai phải fallback URL ứng dụng về `index.html` để hỗ trợ refresh/deep link.

Routes ở `src/App.tsx`: catalog `/`, sản phẩm `/products/:id`, đăng nhập/đăng ký `/login`, giỏ hàng `/cart`, thanh toán `/checkout`, đơn khách hàng `/orders`, và admin `/admin/*`. Build PC giữ placeholder chờ TV2. Layout dùng `Outlet`; các trang dùng Link và hooks React Router. Form admin được khởi tạo lại khi chuyển giữa các loại resource.

UI admin gồm Tổng quan, Sản phẩm, Danh mục, Đơn hàng, Tài khoản, Voucher và Báo cáo. Giữ giao diện Zenith, sidebar đen thu gọn/mobile, biểu đồ SVG, validation từng trường, chọn/upload/preview ảnh và tải báo cáo qua Blob. URL HTTPS của Cloudinary dùng trực tiếp; ảnh `/media/...` cũ được lấy từ origin API qua `ProductImage`.

HTTP qua `src/shared/apiClient.ts`; AuthProvider xác thực lại `/auth/me` khi tải trang. Admin guard chờ khôi phục phiên, giữ URL đích khi đăng nhập, kiểm tra role và xử lý token hết hạn. Backend kiểm tra quyền trên từng request.

TV3 checkout, TV4 orders và TV5 admin dùng cùng dữ liệu đơn thật. Admin duyệt qua lifecycle TV4; chỉ observer của TV4 thay đổi tồn kho. VNPay/MoMo vẫn là giả lập. Xem cấu hình và giới hạn tích hợp ở README gốc.
