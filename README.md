# SalonOS

The Operating System for Salons. Bộ khung React + ASP.NET Core 10 Clean Architecture + PostgreSQL, theo feature/use case và Database First.

## Bắt đầu bằng Docker Compose

Cần Docker Engine/Docker Desktop đang chạy và truy cập được registry image/npm/NuGet khi build lần đầu.

```bash
python3 scripts/setup-local.py
docker compose up --build
```

Web: http://localhost:3000. API liveness: http://localhost:5023/health/live. API readiness: http://localhost:5023/health/ready. PostgreSQL local: localhost:55432, database salonos. Tài khoản ứng dụng `salonos_app`; mật khẩu local nằm trong `.env` được tạo riêng, không commit.

Compose chạy PostgreSQL → SQL migrator → API → web. Liveness chỉ kiểm tra API; readiness kiểm tra kết nối database. Trang web ban đầu hiển thị trạng thái kết nối, không phải Dashboard nghiệp vụ.

Dừng bằng `docker compose down`; giữ volume dữ liệu. Không dùng tùy chọn xóa volume nếu muốn giữ database.

## Phát triển bằng Node và .NET trên máy

Cần Node theo `.nvmrc` và .NET SDK theo `global.json`. Tại repository root:

```bash
python3 scripts/setup-local.py
docker compose up --build -d postgres migrator
dotnet restore server/SalonOS.sln
python3 scripts/dev-api.py
```

Mở terminal khác:

```bash
cd client/web
npm ci
npm run dev
```

Vite proxy chuyển `/health`, `/api`, `/hubs` đến backend. Nếu đổi port, cập nhật `.env` root và `client/web/.env.local` theo `client/web/.env.example`. `VITE_*` là cấu hình công khai, không chứa secrets.

## Kiểm tra

```bash
dotnet build server/SalonOS.sln
dotnet test server/SalonOS.sln
npm --prefix client/web run lint
npm --prefix client/web run build
docker compose config --quiet
```

## Cấu trúc

| Folder | Trách nhiệm |
| --- | --- |
| client/web | FE React, MUI, SCSS thường; shared components/utils trực tiếp dưới src |
| server/src | Api, Application, Domain, Infrastructure, Worker |
| server/tests | Kiểm thử use case và ranh giới dependency |
| server/tools | SQL migrator |
| database | SQL migrations, functions, views, seeds |
| docker | Dockerfiles, nginx và bootstrap PostgreSQL local |
| docs | Yêu cầu, kiến trúc và quy tắc phát triển |

## Phạm vi hiện tại

Đã có project nền, health check, EF DbContext chưa có bảng nghiệp vụ, worker host chưa có job, migrator SQL có checksum/lịch sử/lock và Docker Compose. Chưa có đăng nhập, phân quyền thực thi, màn hình salon, Gmail, chat hoặc tự xếp lịch. Chưa tạo project DocumentProcessing vì chưa triển khai xuất tài liệu.

PostgreSQL được chọn làm mặc định cho bộ khung. Bootstrap PostgreSQL dùng tài khoản quản trị cho migrator trong local; production cần provisioning và giới hạn quyền riêng, HTTPS, backup/restore và theo dõi vận hành. Các image/package được khóa phiên bản nền, cần cập nhật bản vá phù hợp trước khi triển khai thật.

Đọc [tài liệu](docs/README.md), [kiến trúc](docs/tech/backend/clean-architecture.md), [Database First](database/README.md) và [quy tắc phát triển](AGENTS.md).
