# Dữ liệu sản phẩm Xuân Vinh

Nguồn: https://xuanvinh.vn/ · Thu thập ngày 28/11/2026.

- 300 sản phẩm, chia đều 25 sản phẩm cho 12 danh mục.
- 624 ảnh sản phẩm và 6 assets website đã được tải về.
- JSON: `products.json`; assets manifest: `assets.json`; thống kê và các bản ghi bỏ qua: `crawl-report.json`.
- Ảnh crawl và ảnh upload thủ công cùng nằm trực tiếp tại `backend/ElectroShop.Api/wwwroot/media/uploads/`.
- SKU local dùng `XV-{sourceId}`. Mã SKU gốc, link nguồn, nhãn loại hàng gốc và thông số kỹ thuật được giữ trong metadata.

Không suy ra tồn kho từ trạng thái available. Số lượng lấy từ trường inventory_quantity công khai (nhiều bản ghi là 0 dù nguồn cho phép đặt tiếp). Các sản phẩm không có giá dương hoặc ảnh hợp lệ được bỏ qua và thay bằng sản phẩm khác trong cùng bộ ứng viên. Dữ liệu là snapshot phục vụ dự án học tập; không tự đồng bộ giá/kho sau lần crawl này.

## Chạy lại

Từ thư mục repo:

```powershell
python -m pip install -r scripts/requirements-crawl.txt
# Crawl JSON và tải ảnh; giới hạn request, 4 workers và retry khi lỗi tạm thời
python scripts/crawl-xuanvinh.py --limit 300 --images-per-product 3 --workers 4
# Kiểm tra schema, trùng ID/SKU, giá/kho, định dạng, kích thước và hash của ảnh
python scripts/crawl-xuanvinh.py --validate-only
# Sao lưu SQLite trước, nhập trong một transaction
python scripts/crawl-xuanvinh.py --import-only --archive-demo
```

Khởi động API một lần trước khi nhập để tạo schema. Tùy chọn `--archive-demo` chỉ ngừng bán 3 sản phẩm scaffold, không xóa dữ liệu. Backup nằm trong `App_Data/backups/`; database và backups đều được Git bỏ qua. Chạy lại không tạo SKU trùng, không ghi đè tồn kho do admin đã quản lý. Khởi động lại API sau khi nhập bằng script để xóa cache trong bộ nhớ.

Ảnh đã tải sẽ được kiểm tra và dùng lại khi crawl lại. Script chỉ lấy collection products JSON, trang chủ và ảnh công khai, không truy cập account/cart/checkout. Robots được lưu ở `robots.txt`.

## Kiểm tra API và ảnh

Sau khi API chạy:

```powershell
python scripts/test-catalog-assets.py
```

Kiểm tra 624 ảnh trả HTTP 200 và giải mã được, 6 assets, 300 bản ghi SQLite, upload ảnh PNG → WebP, resize, chặn file giả/quá dung lượng/kích thước nhỏ, lưu ảnh upload vào sản phẩm, filter danh mục và thông số/gallery.
