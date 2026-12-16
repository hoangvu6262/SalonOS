# Stack công nghệ

| Lớp | Công nghệ | Trạng thái / vai trò |
| --- | --- | --- |
| Frontend | React | Người dùng lựa chọn |
| Ngôn ngữ FE | TypeScript | Đề xuất cho mô hình dữ liệu và API rõ ràng |
| Build FE | Vite | Đề xuất cho ứng dụng quản trị dạng SPA |
| UI | MUI | Người dùng yêu cầu; MUI Icons là bổ sung đề xuất |
| Form | React Hook Form | Người dùng yêu cầu |
| Validation FE | Zod + @hookform/resolvers | Zod được yêu cầu; resolver kết nối với React Hook Form |
| HTTP client | Axios | Người dùng yêu cầu |
| Lịch | FullCalendar | Người dùng yêu cầu; plugin và license cần chốt |
| Style | SCSS, biên dịch bằng Sass | Người dùng yêu cầu; không dùng CSS Modules |
| API | ASP.NET Core 10 Web API / .NET 10 | Người dùng lựa chọn |
| Quản lý schema | Database First / SQL First | Đã chọn theo TempoDesk; SQL migration riêng, EF mappings theo database |
| ORM | Entity Framework Core | Đề xuất; provider phù hợp database |
| Database | PostgreSQL | Mặc định đã dùng cho bộ khung; chưa triển khai SQL Server |
| Realtime | SignalR | Đề xuất cho chat, thông báo, cập nhật lịch |
| Tác vụ nền | .NET BackgroundService + trạng thái bền vững | Đề xuất ban đầu; có thể tách worker |
| Đóng gói | Docker | Người dùng lựa chọn |
| Điều phối local | Docker Compose | Người dùng lựa chọn |

## Kiến trúc ban đầu

Đã chốt backend Clean Architecture trong modular monolith, chia theo feature/use case ở từng layer; một frontend và một database quan hệ. Module nghiệp vụ gồm Doanh nghiệp/Chi nhánh, Phân quyền, Nhân viên, Lịch/Công việc, Chấm công, Lương, Khách hàng, Chi tiêu, Danh mục, Thống kê, Chat và Email.

Module gọi nghiệp vụ qua ranh giới rõ ràng. Chưa cần microservice, Kubernetes hoặc Redis; chỉ bổ sung khi có yêu cầu vận hành cụ thể.

.NET 10 là LTS. Khi bắt đầu triển khai, chọn bản vá còn hỗ trợ và khóa phiên bản SDK/package/container. Không dùng tag `latest` cho deployment có thể tái lập. Chưa ghi version FE hoặc PostgreSQL cố định vì cần kiểm tra tương thích tại thời điểm khởi tạo.

## Tham khảo

- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy)
- [React](https://react.dev/)
- [Vite](https://vite.dev/guide/)
