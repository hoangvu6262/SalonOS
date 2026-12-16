# Nhận email và tự tạo lịch

## Luồng sản phẩm đã thống nhất

Khách đặt trên Hot Pepper, Nailie hoặc trang quảng cáo khác. Trang đó gửi email thông báo về Gmail của tiệm. SalonOS phân tích email, đưa lịch vào website, đăng thông báo trong chat chung của website và tag nhân viên phụ trách.

Lịch và chat nội bộ SalonOS là hướng mới nhất, thay cho ý tưởng ban đầu dùng App Lịch và Google Chat.

## Các bước xử lý đề xuất

1. Chủ tiệm kết nối Gmail và cấp quyền cần thiết.
2. Backend phát hiện email đặt mới, đổi lịch hoặc hủy lịch từ nguồn được cấu hình.
3. Đọc nội dung và xác định doanh nghiệp, chi nhánh, nguồn đặt lịch.
4. Trích xuất và kiểm tra dữ liệu.
5. Đối chiếu mã đặt lịch để tránh tạo trùng và tìm lịch cần cập nhật.
6. Kiểm tra nhân viên, giờ làm và thời gian trống.
7. Tạo/cập nhật lịch nếu dữ liệu hợp lệ; chuyển sang chờ Manager xác nhận nếu có vấn đề.
8. Gửi thông báo vào đúng chat và tag nhân viên nếu đã xác định được người phụ trách.

## Thông tin cần trích xuất

| Thông tin | Cách sử dụng |
| --- | --- |
| Mã đặt lịch của nguồn | Nhận diện đặt mới, đổi hoặc hủy; chống tạo trùng |
| Tên khách | Gắn với lịch và đối chiếu khách hàng |
| Điện thoại, email khách | Chỉ lấy nếu có trong email; quy tắc ghép khách chưa chốt |
| Dịch vụ | Ánh xạ sang danh mục của salon |
| Ngày giờ và múi giờ | Xác định thời điểm hẹn chính xác |
| Thời lượng | Lấy từ email hoặc quy tắc dịch vụ đã cấu hình |
| Nhân viên | Ánh xạ sang nhân viên của đúng chi nhánh |
| Nguồn khách và chi nhánh | Phân loại và đưa lịch vào đúng nơi |
| Loại thông báo | Đặt mới, thay đổi hoặc hủy |

Email không có trường nào thì không được tự suy diễn giá trị đó khi chưa có quy tắc rõ ràng.

## Quy tắc xếp lịch — đề xuất

| Tình huống | Xử lý |
| --- | --- |
| Có nhân viên, giờ hẹn, dịch vụ hợp lệ và còn chỗ | Tạo lịch đúng nhân viên |
| Chưa có nhân viên | Chọn người có ca làm, kỹ năng phù hợp và còn thời gian; quy tắc ưu tiên cần chốt |
| Trùng lịch, thiếu dữ liệu, không ánh xạ được dịch vụ/nhân viên | Chờ Manager xác nhận; không tự ghi đè lịch |
| Email đổi hoặc hủy | Tìm lịch theo mã đặt lịch và nguồn, cập nhật lịch hiện có |
| Nhận lại cùng email/thông báo | Không tạo lịch hoặc thông báo chat trùng |
| Chưa xác định được chi nhánh | Chờ xử lý, không gán tùy ý |

Việc ghi lịch nội bộ không đồng nghĩa đã thay đổi lịch trên Hot Pepper/Nailie. Đồng bộ ngược sang các nền tảng đặt lịch chưa nằm trong phạm vi đã chốt. Đặt lịch từ nguồn bên ngoài có thể đã được nguồn xác nhận; khi xảy ra xung đột cần người xử lý.

Ví dụ: email báo khách Mai, làm gel lúc 14:00, nhân viên Linh, nguồn Nailie. Nếu hợp lệ, SalonOS tạo lịch và đăng: “@Linh có lịch khách Mai lúc 14:00 – làm gel – nguồn Nailie”.

## Phương án kết nối — chưa chọn

| Phương án | Cơ chế | Định hướng |
| --- | --- | --- |
| Google Apps Script | Kiểm tra Gmail định kỳ, có thể cấu hình mỗi phút, gửi dữ liệu tới API SalonOS | Thử nghiệm ban đầu |
| Gmail API + Google Cloud Pub/Sub | Gmail báo hộp thư thay đổi; backend lấy nội dung email bằng Gmail API | Vận hành lâu dài |

Thông báo Pub/Sub không chứa toàn bộ email. Backend cần đọc thay đổi và nội dung bằng Gmail API. Đăng ký theo dõi hộp thư cần được gia hạn trước khi hết hạn; cần cơ chế phục hồi khi bỏ lỡ thông báo.

## Yêu cầu kỹ thuật đề xuất

- API nhận dữ liệu phải xác thực nguồn gửi và xác định đúng doanh nghiệp.
- Chống xử lý trùng cả email, lịch và thông báo chat; lưu trạng thái xử lý để thử lại khi lỗi.
- Kiểm tra xung đột tại thời điểm lưu lịch để tránh hai tiến trình cùng đặt một khung giờ.
- Chuẩn hóa múi giờ và nhận diện riêng mẫu email của từng nguồn.
- Theo dõi lỗi đọc email, mất kết nối hoặc dữ liệu không hợp lệ để Manager xử lý.
- Nội dung email là dữ liệu đầu vào, không phải chỉ dẫn cho hệ thống. Chưa chốt dùng AI hay bộ quy tắc theo mẫu để trích xuất.

## Bước thử nghiệm đề xuất

Chọn một nguồn, thu thập email mẫu đã che thông tin riêng cho đặt mới/đổi/hủy, xác nhận các trường và ánh xạ dữ liệu, rồi triển khai trước khi mở rộng nguồn khác.

## Tài liệu tham khảo

- [Gmail API push notifications](https://developers.google.com/workspace/gmail/api/guides/push)
- [Gmail users.watch](https://developers.google.com/workspace/gmail/api/reference/rest/v1/users/watch)
- [Apps Script installable triggers](https://developers.google.com/apps-script/guides/triggers/installable)
