# Database First / SQL First

## Quyết định

Người dùng chọn Database First cho backend SalonOS, theo quy trình hiện tại của TempoDesk. Quyết định này độc lập với việc chốt PostgreSQL hay SQL Server.

Đã đối chiếu tài liệu local `TempoDesk/database/README.md` ngày 15/12/2026: TempoDesk lấy SQL migration làm nguồn schema, cập nhật explicit EF entities/mappings cho nghiệp vụ; scaffold chỉ là công cụ tham khảo. Không sao chép nhận định cũ rằng mọi thay đổi đều bắt buộc scaffold. SalonOS đã có runner tại server/tools/SalonOS.DatabaseMigrator và service migrator trong Compose; xem database/README.md để chạy.

## Luồng phát triển

1. Viết SQL thay đổi schema vào file mới trong `database/migrations/`.
2. Chạy migrator trên database phát triển hoặc database thử nghiệm.
3. Kiểm tra bảng, index, constraint và lịch sử áp dụng.
4. Cập nhật EF entities/mappings tương ứng trong Infrastructure.
5. Cập nhật DTO và nghiệp vụ liên quan.
6. Build và chạy integration test trên database thật của provider đã chọn.
7. Commit SQL, mappings và thay đổi ứng dụng cùng nhau.

Database/schema là nguồn cấu trúc dữ liệu; entities không sinh ra schema. Không chạy `dotnet ef migrations add`, `dotnet ef database update`, `Database.Migrate()` hoặc `EnsureCreated()` để quản lý schema ứng dụng.

## Thư mục dự kiến

| Đường dẫn | Mục đích |
| --- | --- |
| database/migrations/ | SQL thay đổi schema và dữ liệu có version |
| database/functions/ | Định nghĩa hàm tham khảo; thay đổi phải đi qua migration |
| database/views/ | Định nghĩa view tham khảo; thay đổi phải đi qua migration |
| database/seeds/ | Dữ liệu tham chiếu/dev được kiểm soát |
| database/scaffold.sh | Công cụ đối chiếu tùy chọn, chỉ tạo khi triển khai |
| server/tools/SalonOS.DatabaseMigrator/ | Runner SQL riêng đã tạo |
| server/src/SalonOS.Infrastructure/Persistence/Entities/ | Entity nghiệp vụ được quản lý bằng tay |
| server/src/SalonOS.Infrastructure/Persistence/Configurations/ | Explicit EF mappings |
| server/src/SalonOS.Infrastructure/Persistence/Generated/ | Scaffold tham khảo, không dùng mặc định cho nghiệp vụ |

Không tạo entity cho bảng vận hành lịch sử migration nếu ứng dụng không cần sử dụng. SQL và provider phải được chốt theo database thực tế, không kỳ vọng cùng một bộ SQL chạy trên cả PostgreSQL và SQL Server.

## Quy tắc SQL và migrator đề xuất

- Tên file tăng theo thứ tự `YYYYMMDDHHMM_description.sql`; không chèn file mới trước migration đã áp dụng.
- Không sửa, đổi tên hoặc xóa file đã áp dụng; tạo migration sửa tiếp.
- Runner ghi lịch sử gồm tên, checksum, thời điểm áp dụng và thời gian chạy; kiểm tra checksum trước khi bỏ qua migration cũ.
- Runner nên phát hiện cả file lịch sử bị thiếu và thứ tự không hợp lệ, tránh các giới hạn hiện được ghi trong tài liệu TempoDesk.
- Runner kiểm soát transaction cho từng migration; không thêm BEGIN/COMMIT trùng lặp trong script thông thường. DDL không hỗ trợ transaction cần cơ chế ngoại lệ rõ ràng trước khi dùng.
- Lỗi thì rollback migration hiện tại khi có thể và không ghi nhận thành công; migration trước đó đã commit vẫn giữ nguyên.
- Đảm bảo chỉ một migrator áp dụng schema tại một thời điểm.
- Giữ file SQL ở LF để checksum ổn định giữa các máy.
- Tài khoản migrator có quyền DDL cần thiết; tài khoản API/worker chỉ có quyền runtime phù hợp.
- Không sửa schema bằng GUI rồi bỏ qua SQL trong repository. Có thể dùng GUI để soạn/thử trên database thử nghiệm, sau đó kiểm chứng bằng script chính thức.
- Không tự chạy seed dev trên production; không đưa bí mật hoặc dữ liệu cá nhân vào seeds.

Runner dùng Npgsql và bảng salonos_migrations.schema_history. Từ repository root chạy `docker compose run --build --rm migrator` sau khi khởi tạo môi trường theo [database README](../../../database/README.md).

## EF Core và scaffold

EF Core vẫn dùng để truy vấn và lưu dữ liệu, dù schema được quản lý bằng SQL. Entity/mapping phải mô tả đúng kiểu cột, nullability, default, khóa, quan hệ và concurrency của database.

Scaffold là tùy chọn để kiểm tra schema, không bắt buộc thay thế persistence đang quản lý bằng tay. Nếu cần chuyển toàn bộ sang generated entities, ghi nhận thành quyết định riêng trước khi thay đổi.

Khi bổ sung scaffold tool:

- Dùng danh sách bảng tường minh; không quét toàn bộ bảng vận hành hoặc bảng ngoài phạm vi.
- Output chỉ vào Persistence/Generated; không ghi đè entity/mapping nghiệp vụ bằng tay.
- Không sinh connection string trong code (`--no-onconfiguring`); không đưa mật khẩu vào command line, log hoặc source.
- Khóa version tool/provider tương thích .NET/EF Core đã chọn.
- Không viết nghiệp vụ trong file generated. Không commit output tham khảo mặc định.
- Review file cũ khi đổi tên/xóa bảng vì scaffold không tự dọn toàn bộ output lỗi thời.

## Kiểm tra và production

Kiểm tra tạo schema từ database rỗng, chạy lại không áp dụng trùng, checksum sai phải dừng, lỗi SQL được xử lý đúng và mappings hoạt động trên database thật. Kiểm tra dữ liệu chéo doanh nghiệp, constraint và xung đột lịch khi thay đổi liên quan.

Production chạy migrator như bước triển khai riêng trước phiên bản ứng dụng cần schema mới. Thay đổi phá vỡ tương thích cần kế hoạch expand/contract và backup/restore; không coi rollback image ứng dụng là rollback database. Hoàn tác bằng migration sửa tiếp hoặc phục hồi đã kiểm chứng, không xóa bản ghi history để giả lập hoàn tác.

## Tham khảo

- [EF Core reverse engineering](https://learn.microsoft.com/en-us/ef/core/managing-schemas/scaffolding/)
- [EF Core CLI](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)
