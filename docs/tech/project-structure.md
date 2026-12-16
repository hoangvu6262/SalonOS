# Cấu trúc dự án

## Quyết định

Người dùng yêu cầu theo cấu trúc TempoDesk: `client/web`, `server/src`, `server/tests`, `server/tools`, `database` và `docker`. Backend dùng Clean Architecture trong modular monolith, tách Api/Application/Domain/Infrastructure và Worker theo trách nhiệm; bên trong mỗi layer chia theo feature/use case.

Điều chỉnh riêng cho SalonOS: component và utils dùng chung nằm trực tiếp tại `client/web/src/components` và `client/web/src/utils`, không nằm trong `shared/` hoặc `ui/components/`. Các quy tắc của SalonOS bên dưới được ưu tiên hơn ví dụ TempoDesk.

Đã đối chiếu thư mục thực tế và README của TempoDesk ngày 15/12/2026. Bộ khung ứng dụng đã được tạo. Các feature nghiệp vụ và project DocumentProcessing chỉ được thêm khi triển khai hành vi tương ứng.

## Cấp repository

| Đường dẫn | Trách nhiệm |
| --- | --- |
| AGENTS.md | Quy tắc bắt buộc cho các lần phát triển |
| docs/ | Yêu cầu và kỹ thuật |
| client/web/ | React + TypeScript + Vite |
| server/SalonOS.sln | Solution backend |
| server/src/SalonOS.Api/ | HTTP contracts, controllers, authorization, middleware, hubs và bootstrap |
| server/src/SalonOS.Application/ | Use case, orchestration, interface cho persistence/tích hợp |
| server/src/SalonOS.Domain/ | Mô hình và quy tắc nghiệp vụ độc lập framework |
| server/src/SalonOS.Infrastructure/ | EF mappings, repositories, email, storage và adapters |
| server/src/SalonOS.Worker/ | Host và xử lý tác vụ nền khi triển khai |
| server/src/SalonOS.DocumentProcessing/ | Tạo/xử lý tài liệu khi có use case thực tế |
| server/tests/ | Unit/integration/API tests theo phạm vi |
| server/tools/SalonOS.DatabaseMigrator/ | Runner SQL First riêng |
| database/ | SQL migrations, functions, views, seeds và scaffold tham khảo |
| docker/ | Dockerfile và cấu hình triển khai container |
| infra/aws/ | Hạ tầng AWS khi được triển khai |
| compose.yaml | Các service local |
| .env.example | Tên biến và giá trị mẫu không chứa secrets |

Không sao chép module Jira, workspace hoặc các chức năng riêng của TempoDesk sang SalonOS khi không có yêu cầu tương ứng.

## Frontend

| Đường dẫn dưới client/web/src/ | Nội dung |
| --- | --- |
| app/ | Bootstrap, providers, shell |
| routes/ | Khai báo route và route guard |
| config/ | Đọc/kiểm tra cấu hình môi trường công khai |
| api/ | Axios instance và chuẩn hóa lỗi HTTP dùng chung |
| components/ | Component dùng chung giữa các feature, kể cả input/form wrapper khi cần |
| utils/ | Hàm tiện ích dùng chung, độc lập UI khi có thể |
| hooks/ | Hook dùng chung |
| constants/ | Hằng số, mã, giới hạn và cấu hình tĩnh dùng chung |
| types/ | Kiểu dữ liệu dùng chung |
| theme/ | MUI Theme |
| styles/ | SCSS toàn cục, tokens và mixins |
| assets/ | Tài nguyên tĩnh |
| features/<feature>/pages/ | Trang chức năng |
| features/<feature>/components/ | Component chỉ phục vụ feature đó |
| features/<feature>/utils/ | Utils chỉ phục vụ feature đó |
| features/<feature>/api/ | API và ánh xạ DTO riêng của feature, dùng Axios client chung |
| features/<feature>/schemas/ | Zod schema cho form |
| features/<feature>/hooks/ | Hook riêng |
| features/<feature>/constants/ | Giá trị nghiệp vụ/configuration tĩnh riêng |
| features/<feature>/types/ | Kiểu dữ liệu riêng |

Ví dụ feature: appointments, employees, customers, attendance, payroll, expenses, roles, chat. Không chia source theo CEO/Manager/Staff vì role tùy chỉnh phải dùng lại cùng chức năng.

Component/utils dùng chung được đặt ở folder cấp `src` tương ứng. Component/utils chỉ có ý nghĩa trong một feature giữ tại feature. Không tạo thêm bản sao trong feature khi đã có phần dùng chung phù hợp. Quy trình kiểm tra tái sử dụng và quy tắc form/constants nằm trong [coding conventions](coding-conventions.md).

SCSS đặt cạnh component/trang khi phù hợp và vẫn là global CSS sau biên dịch; không dùng `.module.scss`.

## Backend và chiều phụ thuộc

| Project | Được phụ thuộc |
| --- | --- |
| SalonOS.Domain | Không phụ thuộc project khác, EF hoặc HTTP framework |
| SalonOS.Application | Domain |
| SalonOS.Infrastructure | Application, Domain |
| SalonOS.Api | Application; Infrastructure tại composition root để đăng ký DI |
| SalonOS.Worker | Application, Infrastructure; DocumentProcessing khi cần |
| SalonOS.DocumentProcessing | Application để triển khai interface xuất/xử lý tài liệu |

Trong Application, nhóm theo module và use case: ví dụ `Appointments/CreateAppointment/`, `Attendance/ApproveAttendance/`. Controller mỏng, gọi use case và ánh xạ HTTP; không tạo service khổng lồ chứa mọi nghiệp vụ.

Domain giữ business invariants; Application điều phối; Infrastructure triển khai persistence/tích hợp. Interface được đặt ở Application, implementation ở Infrastructure. Truy vấn đọc báo cáo có thể có query riêng, không bắt buộc đi qua aggregate repository.

Database First: entity/mapping persistence được quản lý trong Infrastructure; Domain không phụ thuộc vào scaffold. Chi tiết [Database First](database/database-first.md). Không coi bảng SQL và domain model là bắt buộc ánh xạ một-một. Worker dispatch use case thay vì sao chép logic trong API.

Chi tiết bắt buộc về layer, feature và luồng xử lý: [Clean Architecture](backend/clean-architecture.md).
