# Vai trò và phân quyền

## Nguyên tắc đã thống nhất

1. Chức năng tồn tại độc lập với role.
2. CEO, Manager, Staff là role mẫu mặc định.
3. Doanh nghiệp có thể tạo role riêng, chỉnh quyền hoặc tắt role mặc định.
4. Role gồm tên, các quyền cụ thể và phạm vi được áp dụng.
5. Người cấp quyền chỉ được cấp trong thẩm quyền của mình.
6. Luôn có ít nhất một người còn quyền quản trị doanh nghiệp.

## Các lớp kiểm tra truy cập

Một thao tác chỉ được cho phép khi đồng thời đáp ứng:

- Người dùng là thành viên hợp lệ của doanh nghiệp đang truy cập.
- Chức năng tương ứng đang được bật cho doanh nghiệp.
- Người dùng có quyền thực hiện hành động.
- Dữ liệu nằm trong phạm vi chi nhánh, cá nhân hoặc công việc được cấp.

Các kiểm tra phải được thực hiện tại backend, kể cả khi gọi API hoặc truy cập đường dẫn trực tiếp. Quyền xem không tự bao gồm quyền sửa, duyệt, xóa hoặc xuất dữ liệu.

## Role mẫu — phạm vi và quyền đề xuất

| Role | Phạm vi mặc định | Quyền chính đề xuất |
| --- | --- | --- |
| Owner / CEO | Toàn doanh nghiệp | Quản lý chi nhánh, nhân viên, phân quyền, lương, thống kê và danh mục chung |
| Manager | Chi nhánh được giao | Duyệt chấm công, quản lý lịch, khách hàng, chi tiêu theo quyền được cấp |
| Staff | Cá nhân và công việc được giao | Chấm công, xem lịch, cập nhật công việc và xem thông tin khách cần phục vụ |

Đây là mẫu khởi tạo, không phải quyền bắt buộc gắn vĩnh viễn với tên role. “Owner / CEO” là tên đề xuất; tên hiển thị cuối cùng chưa chốt.

## Quyền chi tiết — danh mục đề xuất

| Nhóm | Các hành động tách riêng |
| --- | --- |
| Lịch hẹn / Công việc | Xem cá nhân, xem chi nhánh, tạo, sửa, hủy, xác nhận, phân công |
| Chấm công | Chấm công cá nhân, xem bảng công, duyệt, điều chỉnh |
| Lương | Xem lương cá nhân, xem lương người khác, tính, duyệt, xuất báo cáo |
| Khách hàng | Xem, thêm, sửa, xuất danh sách |
| Chi tiêu | Tạo đề nghị, xem, duyệt, xem báo cáo |
| Nhân viên | Xem hồ sơ, thêm, sửa, gán role |
| Danh mục | Xem, quản lý nguồn khách, phương thức thanh toán, mã lương |
| Thống kê | Xem báo cáo theo phạm vi, xuất dữ liệu |
| Quản trị | Quản lý role, thành viên, chi nhánh, cấu hình chức năng |

Quyền chat và cấu hình kết nối email cần được xác định thêm. Ma trận quyền đầy đủ cho ba role mẫu chưa được chốt.

## Role tùy chỉnh

| Role ví dụ | Quyền ví dụ | Phạm vi |
| --- | --- | --- |
| Lễ tân | Tạo lịch, xem khách hàng; không xem lương | Chi nhánh A |
| Kế toán | Xem chi tiêu, tính lương, xuất báo cáo | Toàn doanh nghiệp |
| Quản lý khu vực | Quản lý lịch, duyệt chấm công | Chi nhánh A và B |

Ví dụ: Linh là Manager tại chi nhánh A1 nhưng là Staff tại A2. Quyền tại A1 không tự áp dụng sang A2. Cách kết hợp nhiều role trùng phạm vi cần được chốt trước khi triển khai.

## Tắt role

- Không cho gán role đã tắt cho người mới.
- Nếu đang có người dùng role, yêu cầu chuyển họ sang role khác trước khi tắt.
- Không được tắt hoặc thay đổi role làm doanh nghiệp mất người quản trị cuối cùng.
- Tắt role không xóa chức năng hoặc dữ liệu nghiệp vụ.

Ví dụ: tạo role Chủ salon đủ quyền quản trị, chuyển tài khoản CEO sang Chủ salon rồi tắt role CEO mặc định. Có thể tạo Trưởng tiệm thay Manager; các chức năng duyệt chấm công và quản lý lịch vẫn sử dụng được qua role mới.

## Tắt chức năng

| Thao tác | Ý nghĩa |
| --- | --- |
| Tắt role Manager | Ngừng sử dụng một tập hợp quyền; các chức năng vẫn còn |
| Bỏ quyền duyệt chấm công khỏi một role | Thành viên không còn được duyệt qua role đó |
| Tắt chức năng Quản lý lương của doanh nghiệp | Mọi role đều không sử dụng được chức năng đó; giữ dữ liệu cũ |

Giao diện nên tách **Vai trò & quyền** và **Cấu hình chức năng**. Quyền chỉ có hiệu lực khi chức năng được bật. Hành vi đối với tác vụ tự động khi tắt chức năng cần được quy định thêm.
