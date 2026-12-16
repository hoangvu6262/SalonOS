# Công nghệ SalonOS

Cập nhật: 15/12/2026. Đã khởi tạo bộ khung FE/BE/database/Docker; các chức năng salon chưa triển khai.

## Mục lục

| Tài liệu | Nội dung |
| --- | --- |
| [coding-conventions.md](coding-conventions.md) | Quy tắc tái sử dụng, form bắt buộc và không magic values |
| [stack.md](stack.md) | Stack và trạng thái quyết định |
| [project-structure.md](project-structure.md) | Cấu trúc thư mục mã nguồn đề xuất |
| [frontend/README.md](frontend/README.md) | React, form, lịch, API và SCSS |
| [backend/clean-architecture.md](backend/clean-architecture.md) | Clean Architecture và cách chia feature/use case theo TempoDesk |
| [backend/README.md](backend/README.md) | API, phân quyền, realtime và tác vụ nền |
| [database/README.md](database/README.md) | PostgreSQL, multi-tenant và SQL migration |
| [database/database-first.md](database/database-first.md) | SQL First theo TempoDesk, mappings và scaffold tham khảo |
| [deployment/README.md](deployment/README.md) | Docker, production và lộ trình AWS |

## Trạng thái

- **Yêu cầu trực tiếp:** React, .NET 10, Docker, Docker Compose; FE dùng React Hook Form, Zod, Axios, FullCalendar, SCSS thường và MUI.
- **Đã dùng cho bộ khung:** TypeScript, Vite, EF Core và PostgreSQL. SignalR vẫn là hướng cho feature realtime sau.
- **Đã khóa:** SDK ở global.json, package FE ở package.json/package-lock.json, NuGet trong csproj. Chưa chốt cơ chế đăng nhập, routing/cache, production hosting và AWS cụ thể.
- **Đã chốt thêm:** backend Clean Architecture theo feature/use case như TempoDesk; Database First / SQL First theo TempoDesk, không dùng EF Code First migrations.
- SQL Server vẫn là phương án được người dùng cân nhắc; tài liệu lấy PostgreSQL làm phương án ưu tiên, chưa triển khai hỗ trợ đồng thời hai database.

Các tài liệu nghiệp vụ và phân quyền trong thư mục cha vẫn là căn cứ về hành vi sản phẩm.

Cấu trúc theo TempoDesk và quy tắc FE đã được người dùng xác nhận; áp dụng theo [cấu trúc dự án](project-structure.md) và [coding conventions](coding-conventions.md).
