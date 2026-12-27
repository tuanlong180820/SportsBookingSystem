# SPORTS BOOKING SYSTEM – HỆ THỐNG ĐẶT LỊCH SÂN THỂ THAO

Dự án demo học phần được xây dựng theo kiến trúc **Modular Monolith**.

## 1. Công nghệ

- Frontend: ReactJS + Vite
- Backend: ASP.NET Core Web API (.NET 8)
- ORM: Entity Framework Core
- Database: PostgreSQL 16
- Authentication: JWT + BCrypt
- Background jobs: Hosted Services
- API documentation: Swagger
- Deployment: Docker Compose + Nginx

## 2. Chức năng hiện có

### Khách hàng
- Đăng ký, đăng nhập.
- Xem danh sách sân bóng đá, cầu lông, tennis.
- Tìm kiếm và lọc sân.
- Tra cứu khung giờ trống theo ngày.
- Tạo lượt giữ chỗ 5 phút.
- Thanh toán mô phỏng.
- Xem lịch sử đặt sân, hủy lịch.
- Nhận thông báo trong hệ thống.

### Quản lý sân
- Thêm, sửa, ngừng hoạt động sân.
- Cấu hình loại sân, địa điểm, giá và trạng thái.
- Quản lý khung giờ và khóa/mở sân hoặc khung giờ bảo trì qua API quản lý trong Swagger.
- Xem danh sách lịch đặt.
- Xem thống kê lượt đặt và doanh thu demo.

### Quản trị viên
- Có quyền quản lý sân.
- Xem danh sách tài khoản và vai trò.

### Kỹ thuật
- JWT và phân quyền theo vai trò.
- BCrypt hash mật khẩu.
- PostgreSQL partial unique index chống đặt trùng; dữ liệu được tổ chức theo schema nghiệp vụ (users, courts, schedules, bookings, payments, notifications, shared).
- Transaction khi tạo giữ chỗ và xác nhận.
- Giữ chỗ tự hết hạn sau 5 phút.
- Worker giải phóng lượt giữ chỗ hết hạn.
- Outbox Worker tạo thông báo nội bộ.
- Swagger, kiểm tra dữ liệu đầu vào và xử lý lỗi chung.

> **Lưu ý:** Thanh toán hiện là mô phỏng để demo luồng nghiệp vụ. Chưa kết nối ngân hàng hoặc cổng thanh toán thật. Email/SMS chưa được gửi ra nhà cung cấp bên ngoài; Outbox hiện tạo thông báo trong hệ thống.

## 3. Cách chạy nhanh bằng Docker

Yêu cầu: cài Docker Desktop và bật Docker Engine.

Mở Terminal/PowerShell tại thư mục chứa `docker-compose.yml`, chạy:

```bash
docker compose up --build
```

Chờ các container khởi động, sau đó truy cập:

- Giao diện: http://localhost:3000
- Swagger API: http://localhost:8080/swagger
- PostgreSQL: localhost:5432

Dừng hệ thống:

```bash
docker compose down
```

Xóa cả dữ liệu demo trong PostgreSQL (cẩn thận):

```bash
docker compose down -v
```

## 4. Tài khoản demo

| Vai trò | Email | Mật khẩu |
|---|---|---|
| Khách hàng | customer@sports.local | Customer@123 |
| Quản lý sân | manager@sports.local | Manager@123 |
| Quản trị viên | admin@sports.local | Admin@123 |

Đây là tài khoản phục vụ học tập. Không sử dụng mật khẩu mặc định trong môi trường thật.

## 5. Chạy riêng từng phần (không dùng Docker)

### 5.1. PostgreSQL

Cài PostgreSQL 16, tạo database `sportsbooking`, sau đó cập nhật connection string trong:

`backend/SportsBooking.Api/appsettings.json`

Ví dụ:

```json
"ConnectionStrings": {
  "Default": "Host=localhost;Port=5432;Database=sportsbooking;Username=postgres;Password=YOUR_PASSWORD"
}
```

### 5.2. Backend

Yêu cầu .NET 8 SDK.

```bash
cd backend/SportsBooking.Api
dotnet restore
dotnet run
```

Chạy unit test (trong terminal khác):

```bash
dotnet test ../SportsBooking.Tests/SportsBooking.Tests.csproj
```

API mặc định: http://localhost:5080  
Swagger: http://localhost:5080/swagger

### 5.3. Frontend

Yêu cầu Node.js 20 trở lên.

```bash
cd frontend
npm install
npm run dev
```

Giao diện: http://localhost:5173

Frontend mặc định gọi API `http://localhost:5080/api`. Nếu chạy API ở địa chỉ khác, tạo file `.env` trong thư mục `frontend`:

```env
VITE_API_URL=http://localhost:5080/api
```

## 6. Cấu trúc thư mục

```text
SportsBookingSystem/
├── backend/
│   └── SportsBooking.Api/
│       ├── Modules/
│       │   ├── Users/
│       │   ├── Courts/
│       │   ├── Schedules/
│       │   ├── Bookings/
│       │   ├── Payments/
│       │   ├── Notifications/
│       │   ├── Administration/
│       │   └── Reports/
│       ├── Contracts/
│       ├── Data/
│       ├── Infrastructure/
│       ├── Workers/
│       ├── Program.cs
│       └── SportsBooking.Api.csproj
│   └── SportsBooking.Tests/
├── frontend/
│   ├── src/
│   │   ├── App.jsx
│   │   ├── api.js
│   │   ├── main.jsx
│   │   └── styles.css
│   ├── Dockerfile
│   └── package.json
├── docker-compose.yml
└── README.md
```

## 7. API chính

| Method | Endpoint | Chức năng |
|---|---|---|
| POST | `/api/auth/register` | Đăng ký |
| POST | `/api/auth/login` | Đăng nhập |
| GET | `/api/courts` | Danh sách sân |
| POST | `/api/courts` | Thêm sân (quản lý) |
| PUT | `/api/courts/{id}` | Sửa sân (quản lý) |
| DELETE | `/api/courts/{id}` | Ngừng hoạt động sân |
| GET | `/api/schedules/available?courtId={id}&date=YYYY-MM-DD` | Tra cứu lịch trống |
| GET/POST/PUT/DELETE | `/api/schedules/slots` | Xem và quản lý khung giờ |
| GET/POST/DELETE | `/api/schedules/blocks` | Khóa/mở sân hoặc khung giờ bảo trì |
| POST | `/api/bookings` | Tạo lượt giữ chỗ |
| GET | `/api/bookings/mine` | Lịch đặt của khách |
| GET | `/api/bookings` | Tất cả lịch đặt (quản lý) |
| POST | `/api/bookings/{id}/cancel` | Hủy lượt đặt |
| POST | `/api/payments/mock/{bookingId}/success` | Thanh toán mô phỏng |
| GET | `/api/notifications` | Thông báo của người dùng |
| GET | `/api/reports/summary` | Thống kê (quản lý) |
| GET | `/api/users` | Danh sách tài khoản (admin) |

## 8. Cơ chế chống đặt trùng

Bảng `SlotReservations` có PostgreSQL partial unique index trên:

- `CourtId`
- `BookingDate`
- `SlotId`

Chỉ các dòng có trạng thái `HELD` hoặc `CONFIRMED` tham gia unique index. Khi tạo booking:

1. Backend xác thực sân, ngày và khung giờ.
2. Mở transaction.
3. Đánh dấu các lượt HELD đã hết hạn là EXPIRED.
4. Tạo Booking và SlotReservation trạng thái HELD.
5. PostgreSQL kiểm tra unique index.
6. Nếu hai yêu cầu cùng chiếm một slot, chỉ một transaction có thể commit; yêu cầu còn lại nhận HTTP 409 Conflict.

Không dựa vào giao diện để chống đặt trùng. Database là lớp kiểm soát cuối cùng.

## 9. Kiểm thử thủ công đề xuất

1. Đăng nhập hai trình duyệt bằng hai tài khoản khách hàng.
2. Chọn cùng một sân, ngày và khung giờ.
3. Gửi hai yêu cầu đặt gần như đồng thời.
4. Xác nhận một yêu cầu thành công, yêu cầu còn lại nhận 409.
5. Với lượt HELD, chờ quá 5 phút để worker chuyển sang EXPIRED.
6. Tạo lại lượt đặt cùng khung giờ và xác nhận có thể giữ chỗ.
7. Thử thanh toán mô phỏng và kiểm tra trạng thái CONFIRMED.
8. Đăng nhập vai trò quản lý để thêm/sửa/ngừng sân.

## 10. Giới hạn cần hoàn thiện trước khi triển khai thật

- Thêm migration EF Core thay cho `EnsureCreated` khi chuyển sang môi trường quản lý schema chính thức.
- Tích hợp cổng thanh toán thật, xác thực chữ ký webhook và đối soát.
- Tích hợp email/SMS provider.
- Bổ sung chính sách hoàn tiền/hủy lịch chi tiết.
- Bổ sung kiểm thử tự động xUnit và kiểm thử tải đồng thời.
- Cấu hình HTTPS, secrets, backup và monitoring cho môi trường production.
- Nếu chạy nhiều API instance, cần cơ chế claim Outbox/worker an toàn để tránh xử lý trùng.

## 11. Ghi chú về dữ liệu

Khi khởi động lần đầu, ứng dụng tạo schema bằng `EnsureCreated` và sinh dữ liệu mẫu. Nếu cần thay đổi cấu trúc bảng trong các lần phát triển tiếp theo, nên chuyển sang EF Core Migrations và không tiếp tục phụ thuộc `EnsureCreated` trên database đã tồn tại.
