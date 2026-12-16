# Clean Architecture theo feature

## Quyết định đã chốt

Backend SalonOS dùng **Clean Architecture**, chia code theo feature và use case bên trong từng layer như TempoDesk. Tổ chức tổng thể là modular monolith, không phải mỗi feature một microservice hoặc một solution riêng.

Clean Architecture xác định chiều phụ thuộc; feature xác định cách nhóm nghiệp vụ trong các layer. Database First vẫn được giữ nguyên và không thay đổi chiều phụ thuộc này.

## Layer và project

| Project | Trách nhiệm | Phụ thuộc project |
| --- | --- | --- |
| SalonOS.Domain | Entity/value object nghiệp vụ, invariant, domain rule/event khi cần | Không có |
| SalonOS.Application | Use case, điều phối transaction qua abstraction, authorization nghiệp vụ, interface | Domain |
| SalonOS.Infrastructure | EF Core, persistence, SQL, Gmail, storage và triển khai interface | Application, Domain |
| SalonOS.Api | Contracts HTTP, controllers, middleware, authorization adapter, hubs và DI | Application; Infrastructure để composition |
| SalonOS.Worker | Host job nền, gọi Application use case | Application, Infrastructure |
| SalonOS.DocumentProcessing | Triển khai xuất/xử lý tài liệu khi có yêu cầu | Application |

Domain không phụ thuộc EF Core, DbContext, ASP.NET, Infrastructure hoặc SDK bên ngoài. Application không tham chiếu Infrastructure, không dùng DbContext, SQL hay SDK nhà cung cấp. API không truy cập DbContext/repository implementation trực tiếp từ controller. Worker không sao chép nghiệp vụ của API.

## Cách chia feature

| Layer | Ví dụ đường dẫn bên trong project |
| --- | --- |
| Domain | Appointments/, Attendance/, Payroll/, Organizations/, Identity/ |
| Application | Appointments/CreateAppointment/, Appointments/RescheduleAppointment/, Attendance/ApproveAttendance/ |
| Application abstractions | Abstractions/Persistence/, Abstractions/Authentication/, Abstractions/Integrations/ |
| Api contracts | Contracts/Appointments/, Contracts/Attendance/ |
| Api controllers | Controllers/V1/AppointmentsController.cs, Controllers/V1/AttendanceController.cs |
| Infrastructure | Persistence/Configurations/Appointments/, Persistence/Repositories/Appointments/, Email/, Realtime/ |
| Worker | Jobs/Email/, Jobs/Notifications/ |

Một use case có request/command/query, handler và result/validation khi cần. Tên file có thể là `CreateAppointmentCommand.cs`, `CreateAppointmentHandler.cs` và `CreateAppointmentResult.cs`; không tạo file rỗng hoặc bắt buộc mọi use case có đủ các loại này.

Không gom toàn bộ thành AppointmentService/EmployeeService khổng lồ. Không cần tạo project riêng cho mỗi feature. Code chung chỉ được đưa vào Common/Abstractions khi thực sự dùng chung; tìm implementation có sẵn trước khi bổ sung.

## Luồng CreateAppointment minh họa

1. Controller nhận HTTP request và ánh xạ thành input của use case.
2. Authentication/authorization adapter cung cấp danh tính và ngữ cảnh đã xác minh. Application kiểm tra permission, doanh nghiệp, chi nhánh và chức năng được bật cho tài nguyên liên quan.
3. Handler gọi abstraction đọc lịch/nhân viên, điều phối việc tạo lịch; Domain bảo vệ quy tắc nghiệp vụ.
4. Infrastructure triển khai truy vấn và lưu dữ liệu, áp dụng transaction/constraint/concurrency để ngăn lịch trùng ngay khi ghi.
5. Use case trả kết quả; API chuyển thành response hoặc ProblemDetails. Việc gửi chat được ghi nhận bền vững và thực hiện sau commit theo cơ chế được chọn.

Kiểm tra tại API không thay thế kiểm tra nghiệp vụ trong use case vì cùng use case có thể được gọi từ worker hoặc tích hợp email.

## Persistence và Database First

SQL migrations định nghĩa schema trước; EF entities/mappings được cập nhật trong Infrastructure theo database. Model persistence và Domain có thể khác nhau; mapper đặt trong Infrastructure khi cần. Không đưa generated models làm hợp đồng public của API hoặc làm dependency của Application.

Scaffold chỉ dùng tham khảo theo quy trình TempoDesk hiện tại, không sửa bằng tay các file generated. Chi tiết: [Database First](../database/database-first.md).

## Quy tắc triển khai

- Giữ HTTP DTO tách khỏi persistence entity; không trả trực tiếp EF entity qua API.
- Interface thuộc tầng sử dụng abstraction; implementation thuộc Infrastructure hoặc adapter tương ứng.
- Dùng repository rõ mục đích cho thao tác aggregate và abstraction query riêng cho báo cáo khi phù hợp; không ép mọi truy vấn qua generic repository.
- Không bắt buộc MediatR, AutoMapper hoặc framework CQRS; lựa chọn thư viện chưa chốt. Command/query là cách tổ chức use case, không tự đồng nghĩa phải dùng một thư viện.
- Áp dụng quy tắc không magic values và tái sử dụng trong [coding conventions](../coding-conventions.md).
- Chỉ tạo project bổ trợ và folder khi có hành vi thực tế cần triển khai.

## Kiểm tra khi có source

Kiểm tra project references theo chiều đã định, unit test quy tắc Domain/Application và integration test persistence/permission trên database thật. Kiểm thử API cho hợp đồng HTTP và ranh giới truy cập. Đã có solution, feature SystemHealth/GetReadiness và test kiểm tra dependency của core; các kiểm thử nghiệp vụ sẽ bổ sung theo feature.
