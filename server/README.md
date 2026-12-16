# SalonOS Server

.NET 10 Clean Architecture trong modular monolith. Application chia theo feature/use case. Hiện có feature kỹ thuật SystemHealth/GetReadiness; chưa tạo placeholder nghiệp vụ.

| Project | Phụ thuộc |
| --- | --- |
| Domain | Không có project khác |
| Application | Domain |
| Infrastructure | Application, Domain |
| Api | Application, Infrastructure tại composition root |
| Worker | Application, Infrastructure |
| DatabaseMigrator | Npgsql, chạy riêng với tài khoản schema |

Controller health mỏng; readiness gọi Application abstraction, Infrastructure kiểm tra kết nối EF Core. Domain không phụ thuộc EF/HTTP. DbContext không chạy EnsureCreated/Migrate.

Build từ root: `dotnet build server/SalonOS.sln`. Test: `dotnet test server/SalonOS.sln`. Chạy API local bằng `python3 scripts/dev-api.py` sau khi chuẩn bị database theo README root. Worker hiện là host rỗng chưa xử lý email; chưa đưa vào Compose để tránh ngụ ý có job đang chạy.

[Clean Architecture](../docs/tech/backend/clean-architecture.md), [Database First](../database/README.md).
