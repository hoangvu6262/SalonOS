# Những điểm cần hoàn thiện

Các mục dưới đây chưa được chốt; không tự coi là yêu cầu đã phê duyệt.

## Thiếu dữ liệu từ cuộc trò chuyện cũ

- Ảnh và mockup các trang Lịch hẹn / Công việc, Chi tiêu, Nhân viên.
- Danh sách mã lương trong ảnh, mã đầu tiên cần loại bỏ và tên mô tả thay thế.
- Danh sách phương thức thanh toán và nguồn khách cụ thể.
- File mockup tổng thể: chưa có file trong workspace để đối chiếu.

## Doanh nghiệp, chi nhánh và quyền

- Ma trận quyền chính xác cho CEO, Manager, Staff khi khởi tạo.
- Tên hiển thị Owner/CEO và cơ chế sở hữu doanh nghiệp.
- Cách cộng gộp nhiều role cùng phạm vi, quyền mặc định khi chưa được cấp, có hỗ trợ quyền từ chối riêng hay không.
- Khả năng chi nhánh bổ sung hoặc ghi đè danh mục do doanh nghiệp tạo.
- Chia sẻ hồ sơ khách hàng và lịch sử dịch vụ giữa các chi nhánh.
- Phạm vi chat: chi nhánh, toàn doanh nghiệp hoặc cả hai; quyền tham gia và xem lịch sử.
- Quyền hỗ trợ của quản trị SalonOS khi doanh nghiệp yêu cầu trợ giúp.
- Cách tắt chức năng ảnh hưởng đến tác vụ nền và tích hợp email.

## Đặt lịch và email

- Chọn Apps Script hay Gmail API/Pub/Sub; chưa kết nối Gmail nào.
- Một Gmail cho từng chi nhánh hay hộp thư chung có quy tắc phân tuyến.
- Nguồn email đầu tiên và mẫu đặt mới/đổi/hủy.
- Quy tắc ghép khách, ánh xạ dịch vụ và tên nhân viên.
- Thời lượng dịch vụ, thời gian nghỉ giữa lịch, ghế/phòng hoặc tài nguyên dùng chung.
- Cách ưu tiên nhân viên khi khách chưa chọn người.
- Lịch hợp lệ có tự xác nhận ngay hay cần Manager duyệt theo cấu hình.
- Trạng thái nghiệp vụ và cách thông báo khi đổi/hủy hoặc xung đột.

## Các chức năng nghiệp vụ khác

- Công thức lương, mã lương, chu kỳ tính và duyệt lương.
- Quy tắc chấm công, điều chỉnh và xác nhận.
- Trường chi tiêu, chứng từ và quy trình duyệt.
- Chỉ số thống kê và nội dung báo cáo.
- Các chức năng khác nhau theo loại salon.

## Công nghệ và triển khai

- Đã chốt BE Clean Architecture theo feature/use case trong từng layer; cấu trúc theo TempoDesk, shared FE components/utils ở cấp src, mọi form dùng React Hook Form + Zod, kiểm tra tái sử dụng trước feature và không magic values. Xem [quy tắc phát triển](tech/coding-conventions.md).

- React, ASP.NET Core 10, Docker và Docker Compose là lựa chọn được người dùng nêu; thư viện FE được ghi trong [tài liệu công nghệ](tech/README.md).
- PostgreSQL là phương án ưu tiên đề xuất; SQL Server vẫn đang được cân nhắc. Cần chốt trước khi viết SQL schema/migration. Backend đã chốt Database First theo TempoDesk.
- TypeScript, Vite, EF Core, SignalR và worker là định hướng đề xuất.
- Đã tạo SQL migrator Npgsql với bảng salonos_migrations.schema_history; dùng explicit EF mappings, scaffold tham khảo theo TempoDesk hiện tại.
- Package nền đã khóa phiên bản; backend dùng xUnit cho test nền. Chưa chốt cơ chế đăng nhập, routing/cache và công cụ kiểm thử FE.
- Cần xác định view FullCalendar và license nếu dùng resource/timeline.
- AWS là hướng mở rộng tương lai; chưa chọn region, tài nguyên, ngân sách hoặc lịch chuyển.

## Trạng thái hiện tại

Đã tạo bộ khung React/.NET, Compose PostgreSQL, SQL migrator, health check và worker host. Chưa có bảng nghiệp vụ, kết nối Gmail hoặc chức năng phân quyền đã triển khai. Đã ghi định hướng stack và thư viện FE; các quyết định còn mở được liệt kê ở trên. Chưa chốt lịch phát triển hoặc phạm vi phiên bản đầu tiên đầy đủ.
