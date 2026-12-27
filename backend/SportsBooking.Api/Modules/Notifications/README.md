# Module Notifications

Đọc thông báo nội bộ được tạo từ Outbox. Chưa gửi email/SMS ra nhà cung cấp ngoài.

Các controller và nghiệp vụ của module được đặt trong thư mục con tương ứng. Các module dùng chung hợp đồng DTO tại `Contracts` và dữ liệu qua `AppDbContext` trong phiên bản demo; khi mở rộng, cần siết chặt interface công khai và không truy cập trực tiếp service nội bộ của module khác.
