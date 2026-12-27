# Module Reports

Tổng hợp số sân, lượt đặt và doanh thu thanh toán mô phỏng.

Các controller và nghiệp vụ của module được đặt trong thư mục con tương ứng. Các module dùng chung hợp đồng DTO tại `Contracts` và dữ liệu qua `AppDbContext` trong phiên bản demo; khi mở rộng, cần siết chặt interface công khai và không truy cập trực tiếp service nội bộ của module khác.
