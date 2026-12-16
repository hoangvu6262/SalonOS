# Backend

## Nền tảng

ASP.NET Core 10 Web API trên .NET 10. Đề xuất EF Core cho truy cập database, SignalR cho realtime và BackgroundService cho tác vụ nền ban đầu.

## Kiến trúc đã chốt

Dùng **Clean Architecture, tổ chức theo feature/use case trong từng layer như TempoDesk**: Api, Application, Domain, Infrastructure; Worker và DocumentProcessing khi cần. Chiều phụ thuộc và ví dụ tổ chức: [clean-architecture.md](clean-architecture.md).

## Database First

Schema quản lý bằng SQL migration; EF Core entities/mappings cập nhật theo database như TempoDesk hiện tại. Scaffold chỉ dùng đối chiếu khi cần. Không dùng EF migrations hoặc để API tự tạo/sửa schema. Chi tiết: [Database First](../database/database-first.md).

## API và nghiệp vụ

- API có hợp đồng DTO rõ ràng, tài liệu OpenAPI và cấu trúc lỗi nhất quán, ưu tiên ProblemDetails.
- Phân trang và lọc tại server cho danh sách lớn; không tải toàn bộ khách hàng/nhân viên để lọc tại trình duyệt.
- Backend chịu trách nhiệm validation, tính lương, kiểm tra lịch, chuyển trạng thái và transaction.
- Xác thực là nhận diện người dùng; phân quyền là quyền hành động trên đúng doanh nghiệp, chi nhánh và dữ liệu.
- Quyền được kiểm tra theo mã permission và scope; không hard-code tên CEO/Manager/Staff trong nghiệp vụ.
- Cấu hình bật chức năng được kiểm tra riêng. Tắt role không xóa module hoặc dữ liệu.
- Ghi nhận người thực hiện và thay đổi quan trọng: gán quyền, sửa chấm công, duyệt lương và đổi/hủy lịch.

Chi tiết xem [phân quyền](../../roles-and-permissions.md). Cơ chế đăng nhập/identity provider chưa chốt.

## Realtime

SignalR phục vụ chat và thông báo cập nhật. Membership vào group/hub được backend kiểm tra theo doanh nghiệp, chi nhánh và quyền xem. Client không được tự chọn group để vượt phạm vi.

Database lưu chat và trạng thái nghiệp vụ; kết nối realtime chỉ vận chuyển cập nhật. Khi reconnect, client tải lại dữ liệu cần thiết. Khi scale nhiều API instance, cần thiết kế backplane/routing phù hợp và kiểm tra yêu cầu sticky sessions theo cấu hình SignalR; chưa chọn giải pháp cụ thể.

## Email và worker

- Tác vụ email lưu trạng thái bền vững, chống trùng và có retry/backoff giới hạn.
- Đặt khóa duy nhất thích hợp cho email và booking nguồn; kiểm tra xung đột lịch trong transaction.
- Không coi BackgroundService tự cung cấp hàng đợi bền vững. Khi có nhiều instance, cần cơ chế claim/lease hoặc hàng đợi để tránh xử lý đồng thời.
- Lưu lịch và ghi công việc thông báo trong cùng transaction theo hướng outbox khi cần bảo đảm gửi sau commit.
- Có thể chạy worker trong API lúc đầu, tách tiến trình khi cần vận hành độc lập.

Luồng nghiệp vụ chi tiết: [email booking](../../email-booking-workflow.md). Backend trên AWS vẫn có thể nhận thông báo từ Google Pub/Sub và gọi Gmail API.

## Vận hành đề xuất

Health/readiness endpoint, structured logs, correlation ID và graceful shutdown. Không ghi secrets hoặc nguyên nội dung email/khách hàng vào log mặc định. Khi chạy nhiều instance, quản lý khóa bảo vệ cookie và các trạng thái chia sẻ phù hợp với cơ chế xác thực đã chọn.
