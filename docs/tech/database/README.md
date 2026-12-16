# Database

## Lựa chọn

PostgreSQL là phương án ưu tiên đề xuất cho dự án mới. SQL Server vẫn là lựa chọn thay thế do người dùng có kinh nghiệm với hệ sinh thái này. Đã có cấu hình PostgreSQL local và SQL migration foundation cho lịch sử schema; chưa có bảng nghiệp vụ. Người dùng đã chọn Database First theo cách làm hiện tại của TempoDesk.

Đề xuất EF Core với provider Npgsql nếu chọn PostgreSQL; nếu chọn SQL Server dùng provider tương ứng. Không xây lớp hỗ trợ hai database song song ở bản đầu. Chọn phiên bản provider tương thích với EF Core/.NET đã khóa.

## So sánh theo dự án

| Tiêu chí | PostgreSQL | SQL Server |
| --- | --- | --- |
| Phù hợp dữ liệu SalonOS | Có | Có |
| Kinh nghiệm sẵn có | Cần làm quen công cụ/cú pháp | Người dùng đã quen SSMS/SQL Server |
| Mac Apple Silicon local | Thuận tiện cho hướng container đa kiến trúc | Container SQL Server được Microsoft hỗ trợ trên Linux Intel/AMD x86-64 |
| AWS tương lai | Có RDS for PostgreSQL | Có dịch vụ RDS for SQL Server; cần đánh giá edition/license và cấu hình |

Không coi database là cơ chế phân quyền hoàn chỉnh. Chọn SQL Server cũng không yêu cầu đổi React hoặc ASP.NET Core.

## Multi-tenant — đề xuất

Ban đầu dùng chung database/schema, bảng nghiệp vụ có OrganizationId và khi cần BranchId. Membership/role assignment lưu scope riêng. Truy vấn, ràng buộc và thao tác ghi đều phải giới hạn đúng doanh nghiệp.

- Unique key và foreign key cần ngăn tham chiếu chéo doanh nghiệp, không chỉ dựa vào filter ở ứng dụng.
- EF query filter có thể hỗ trợ nhưng phải kiểm tra raw SQL, job nền và các đường bỏ qua filter.
- PostgreSQL Row-Level Security có thể bổ sung lớp bảo vệ. Chỉ bật khi thiết kế rõ session context, connection pooling, vai trò database và kiểm thử; không thay thế quyền nghiệp vụ ở API.
- Không công khai cổng database ra Internet trong mô hình production đề xuất.

## Dữ liệu và thay đổi schema

- Lưu thời điểm tuyệt đối theo UTC; lưu múi giờ chi nhánh để diễn giải lịch và ngày làm việc. Ngày thuần túy không ép thành timestamp nếu không phù hợp.
- Tiền dùng decimal/numeric và có quy tắc tiền tệ/làm tròn; không dùng float cho tính lương.
- Có concurrency control cho sửa lịch/chấm công và transaction cho các thay đổi liên quan.
- Ràng buộc chống trùng email/booking và chiến lược chống lịch chồng nhau cần thiết kế theo tài nguyên/thời lượng cụ thể.
- Quản lý schema bằng SQL migration versioned trong source control, chạy qua migrator riêng. Không dùng EF Code First migrations. Production áp dụng SQL một lần bằng bước deployment có kiểm soát; API/worker không tự sửa schema.
- Sao lưu, retention và phục hồi phải được kiểm tra. Docker volume giữ dữ liệu qua restart nhưng không thay thế backup.

## Tham khảo

- [PostgreSQL Row Security](https://www.postgresql.org/docs/17/ddl-rowsecurity.html)
- [SQL Server container support](https://learn.microsoft.com/en-us/sql/linux/install-upgrade/setup?view=sql-server-ver17)
- [Npgsql EF Core provider](https://www.npgsql.org/efcore/)

## Database First theo TempoDesk

Schema được định nghĩa bằng SQL trước, EF Core ánh xạ schema đã có. Xem [quy trình Database First](database-first.md) để biết cách tổ chức SQL, cập nhật mappings, scaffold tham khảo và kiểm tra thay đổi.
