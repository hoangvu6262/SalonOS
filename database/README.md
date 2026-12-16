# Database First

PostgreSQL là mặc định của bộ khung. SQL migration là nguồn schema; cập nhật EF mappings theo database, không dùng Code First hoặc API tự migrate.

## Local

Từ repository root:

```bash
python3 scripts/setup-local.py
docker compose up -d postgres
docker compose run --build --rm migrator
```

Migrator đọc SQL từ database/migrations. Migration foundation chỉ tạo schema riêng `salonos_migrations` và bảng `schema_history`; chưa có bảng nghiệp vụ.

## Thay đổi tiếp theo

1. Tạo file `YYYYMMDDHHMM_description.sql` mới, đứng sau file cuối theo thứ tự tên.
2. Viết SQL; không thêm BEGIN/COMMIT vì runner quản lý transaction.
3. Chạy migrator, kiểm tra schema.
4. Cập nhật explicit entities/mappings trong Infrastructure và kiểm thử database thật.
5. Commit SQL cùng thay đổi backend.

Runner khóa theo session bằng PostgreSQL advisory lock, kiểm tra checksum toàn bộ lịch sử, file bị mất và migration chèn sai thứ tự trước khi áp dụng batch. Mỗi file chạy trong transaction; lỗi không ghi nhận thành công. Không sửa/xóa/đổi tên SQL đã áp dụng.

Functions/views trong folder tham khảo không tự được chạy; thay đổi phải đưa vào SQL migration. Seeds dev không tự chạy trên production. Scaffold chưa có script vì chưa có bảng nghiệp vụ và chỉ là công cụ đối chiếu theo cách TempoDesk hiện tại.

Khởi tạo role trong docker/postgres/init.sh chỉ chạy khi volume rỗng. Đổi mật khẩu trong .env không tự cập nhật role trong volume cũ; cần đổi có kiểm soát trong database. Runtime user không được quyền schema history, không có quyền tạo bảng. Bootstrap migrator là PostgreSQL admin cho local; production cần role DDL giới hạn riêng.

[Quy trình chi tiết](../docs/tech/database/database-first.md).
