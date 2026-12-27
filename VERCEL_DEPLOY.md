# SportsBooking – triển khai lên Vercel (bản chuẩn bị bước 1)

## Kiến trúc

- Frontend: React + Vite, đóng gói bằng `frontend/Dockerfile` (Nginx).
- Backend: ASP.NET Core 8 Web API, đóng gói bằng `backend/SportsBooking.Api/Dockerfile`.
- Database: PostgreSQL bên ngoài Vercel (ví dụ Neon hoặc một PostgreSQL managed khác).
- `vercel.json` định tuyến `/api/*` và `/swagger*` đến backend; các đường dẫn còn lại đến frontend.

## Thay đổi đã thực hiện

1. Frontend dùng `/api` làm API base mặc định. Vì vậy trình duyệt gọi API cùng origin, không cần hard-code localhost và không cần cấu hình CORS cho luồng frontend thông thường.
2. Backend đọc biến môi trường `PORT` và bind vào `0.0.0.0` để tương thích Container Runtime.
3. Backend container mặc định lắng nghe cổng 80, là cổng mặc định Vercel Container Runtime.
4. Thêm `vercel.json` để triển khai frontend và backend như hai container service trong cùng một Vercel project.
5. Giữ `docker-compose.yml` cho phát triển local; các chỉnh sửa trên không thay thế Docker Compose.

## Biến môi trường cần cấu hình trên Vercel

Cấu hình ở Project Settings → Environment Variables (Production và Preview nếu cần):

- `ConnectionStrings__Default`: PostgreSQL connection string do nhà cung cấp database cấp. Bật SSL theo hướng dẫn nhà cung cấp; nếu dùng Neon, dùng pooled connection string cho ứng dụng.
- `Jwt__Issuer`: ví dụ `SportsBooking`.
- `Jwt__Key`: chuỗi bí mật ngẫu nhiên, tối thiểu 32 bytes; không dùng khóa mẫu trong source.
- `Booking__HoldMinutes`: `5`.

Không commit connection string hoặc JWT secret vào Git.

## Cần hoàn thành trước khi bật Production

Bản source gốc hiện có hai `BackgroundService` chạy vòng lặp vô hạn (`BookingExpirationWorker`, `OutboxDispatcherWorker`). Container Functions có thể scale về 0 khi không có request, vì vậy không được dựa vào các vòng lặp này cho tác vụ nền bền vững. Cần chuyển phần hết hạn giữ chỗ và xử lý Outbox sang endpoint tác vụ được bảo vệ + Vercel Schedules/Cron hoặc một worker service chạy liên tục.

Ngoài ra, source hiện gọi `EnsureCreatedAsync()` khi khởi động và tự seed tài khoản demo. Trước production cần chuyển sang EF Core Migrations, tách seed demo khỏi production, và kiểm tra việc khởi tạo đồng thời khi Vercel scale nhiều instance.

Cần kiểm tra giới hạn kích thước image/container, thời gian thực thi, chi phí Container Runtime và kết nối PostgreSQL trước khi chọn gói Vercel. Container Runtime hiện ở trạng thái beta.

## Kiểm tra local trước khi deploy

Từ thư mục gốc chứa `docker-compose.yml`:

```powershell
docker compose up --build
```

Kiểm tra:

- Frontend: http://localhost:3000
- Backend health/root: http://localhost:8080/
- Swagger: http://localhost:8080/swagger

Docker Compose truyền `VITE_API_URL=http://localhost:8080/api` khi build frontend để luồng local tiếp tục hoạt động.

## Triển khai Vercel sau khi hoàn tất các mục production

1. Push thư mục dự án lên GitHub.
2. Import repository trong Vercel, chọn thư mục gốc repository (nơi có `vercel.json`).
3. Vercel sẽ đọc `vercel.json` để build hai container service.
4. Thêm Environment Variables trước khi triển khai Production.
5. Kiểm tra `/`, `/api` (qua các endpoint thực tế), `/swagger` và luồng đăng nhập/đặt sân.

Lưu ý: Đây là bản chuẩn bị cấu hình triển khai, chưa phải bản Production-ready cho đến khi xử lý BackgroundService, migrations, secrets và kiểm thử deployment thực tế.
