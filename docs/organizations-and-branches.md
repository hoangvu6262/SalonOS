# Doanh nghiệp và chi nhánh

## Mô hình đề xuất

| Cấp | Ý nghĩa | Ví dụ |
| --- | --- | --- |
| Nền tảng SalonOS | Hệ thống phục vụ các doanh nghiệp | Quản lý đăng ký, gói dịch vụ, trạng thái tài khoản |
| Doanh nghiệp | Đơn vị sở hữu dữ liệu độc lập | Beauty A, Spa B |
| Chi nhánh | Điểm kinh doanh thuộc một doanh nghiệp | Nail A1, Hair A2 thuộc Beauty A |
| Thành viên | Người dùng được cấp quyền trong doanh nghiệp và phạm vi cụ thể | Linh là Manager tại A1, Staff tại A2 |

Một doanh nghiệp có thể có nhiều chi nhánh và nhiều loại hình salon. Một tài khoản có thể tham gia nhiều doanh nghiệp; quyền phải được xác định lại theo doanh nghiệp và chi nhánh đang chọn.

## Ranh giới dữ liệu

- CEO của doanh nghiệp A không được truy cập dữ liệu doanh nghiệp B.
- Việc đổi doanh nghiệp hoặc chi nhánh không mang theo quyền từ ngữ cảnh trước.
- Quản trị nền tảng tách khỏi quản trị doanh nghiệp; không mặc định được xem lương, khách hàng và chat của mọi doanh nghiệp.
- Backend phải kiểm tra quyền trên dữ liệu thực tế; không chỉ ẩn menu hoặc tin vào mã doanh nghiệp do trình duyệt gửi lên.

## Dữ liệu dùng chung và dữ liệu chi nhánh

| Dữ liệu | Định hướng phạm vi | Ghi chú |
| --- | --- | --- |
| Nguồn khách hàng | Doanh nghiệp thiết lập, chi nhánh sử dụng | Đã yêu cầu dữ liệu cấp dưới phụ thuộc cấu hình cấp trên |
| Phương thức thanh toán | Doanh nghiệp thiết lập, chi nhánh sử dụng | Chỉ người có quyền mới được sửa danh mục |
| Mã lương | Đề xuất doanh nghiệp thiết lập | Khả năng chi nhánh bổ sung chưa chốt |
| Lịch hẹn / Công việc | Chi nhánh và nhân viên liên quan | CEO có thể xem nhiều chi nhánh khi được cấp quyền |
| Chấm công, chi tiêu | Chi nhánh và người liên quan | Phạm vi xem, sửa, duyệt được cấp riêng |
| Chat | Đề xuất theo chi nhánh | Chat toàn doanh nghiệp và thành viên phòng chat chưa chốt |
| Khách hàng | Có thể dùng chung trong doanh nghiệp | Quyền xem hồ sơ và lịch sử giữa chi nhánh chưa chốt |
| Kết nối Gmail | Gắn với doanh nghiệp và quy tắc xác định chi nhánh | Phải xác định đúng chi nhánh trước khi tạo lịch |

Ví dụ: Beauty A tạo nguồn khách Nailie và phương thức Chuyển khoản. Manager và Staff tại Nail A1 chọn các giá trị đó khi xử lý công việc. Không tự động dùng danh mục của Spa B.

## Định hướng dữ liệu kỹ thuật — đề xuất

- Có thực thể riêng cho Doanh nghiệp, Chi nhánh, Tài khoản, Thành viên, Role, Quyền và Gán role theo phạm vi.
- Dữ liệu nghiệp vụ mang mã doanh nghiệp; dữ liệu cấp chi nhánh mang thêm mã chi nhánh.
- Gán role gắn với thành viên và phạm vi, không lưu một role toàn cục duy nhất trên tài khoản.
- Cấu hình chức năng cấp doanh nghiệp tách khỏi danh sách quyền của role.

Chưa chọn công nghệ, nhà cung cấp xác thực hoặc phương án cơ sở dữ liệu cụ thể.
