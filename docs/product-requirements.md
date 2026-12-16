# Phạm vi sản phẩm

## Đã thống nhất

- Hỗ trợ nhiều doanh nghiệp salon độc lập và nhiều chi nhánh.
- Không giới hạn ở tiệm nail; có thể phục vụ tóc, mi, spa và loại hình salon khác.
- CEO, Manager và Staff là ba role mẫu mặc định, có thể tùy chỉnh hoặc tắt theo quy tắc phân quyền.
- Bỏ trang Dashboard của cả ba role. Chức năng Thống kê vẫn được giữ.
- Gộp Đặt lịch hẹn và Công việc thành một chức năng **Lịch hẹn / Công việc**.
- Chức năng tách khỏi role; quyền truy cập do role và phạm vi quyết định.

## Ưu tiên chức năng ban đầu

| Role mẫu | Các chức năng ưu tiên theo yêu cầu |
| --- | --- |
| CEO | Quản lý lương, Nhân viên, Thống kê |
| Manager | Xác nhận chấm công, xác nhận Lịch hẹn / Công việc, Khách hàng |
| Staff | Chấm công, Lịch hẹn / Công việc, Khách hàng |

Bảng này thể hiện ưu tiên ban đầu, không phải ma trận quyền cuối cùng hoặc giới hạn cố định của role.

## Các trang và yêu cầu đã trao đổi

| Trang / chức năng | Yêu cầu |
| --- | --- |
| Lịch hẹn / Công việc | Quản lý chung lịch đặt và công việc; hỗ trợ tiếp nhận lịch từ email |
| Khách hàng | Bỏ nhóm khách hàng; thêm Nguồn khách trong popup liên quan |
| Chi tiêu | Có trang cho Staff và Manager; trường dữ liệu cụ thể cần bổ sung từ ảnh cũ |
| Nhân viên | Có số điện thoại bên cạnh các thông tin trong ảnh cũ |
| Danh sách mã lương | Lấy các mã trong ảnh, bỏ mã đầu tiên; đặt tên mô tả dễ nhớ hơn; chưa có nội dung ảnh để liệt kê |
| Phương thức thanh toán | Sử dụng các phương thức trong ảnh cũ; danh sách cụ thể chưa có |
| Nguồn khách hàng | Có trang quản lý; bỏ trường Loại sản phẩm |
| Chat chung | Tự động thông báo lịch mới và tag nhân viên phụ trách |
| Quản lý lương | Thuộc ưu tiên ban đầu của CEO; công thức và quy trình chi tiết chưa chốt |
| Thống kê | Thuộc ưu tiên ban đầu của CEO; chỉ số cụ thể chưa chốt |

## Định hướng mở rộng

Loại hình salon quyết định dịch vụ và chức năng cần sử dụng; role quyết định người dùng được làm gì. Không tạo riêng các role kỹ thuật như “Manager Nail” và “Manager Hair” chỉ để phân biệt loại hình.

Các ví dụ về role Lễ tân, Kế toán, Quản lý khu vực là khả năng mở rộng, không phải role bắt buộc phải có ở bản đầu.
