# Quy tắc phát triển bắt buộc

Các quy tắc dưới đây do người dùng yêu cầu, áp dụng cho code mới và thay đổi liên quan. Xem thêm [AGENTS.md](../../AGENTS.md).

## Kiểm tra tái sử dụng trước mỗi chức năng

1. Đọc yêu cầu và xác định các phần UI, form, xử lý dữ liệu và quy tắc cần dùng.
2. Tìm bằng `rg` trong components, utils, hooks, constants và các feature hiện có; backend kiểm tra use case/helper tương ứng.
3. Đọc implementation và nơi đang sử dụng, đánh giá mức phù hợp; không chỉ so tên file.
4. Tái sử dụng phần đã có. Nếu cần mở rộng, giữ tương thích với người dùng hiện tại và kiểm tra các nơi bị ảnh hưởng.
5. Chỉ tạo mới khi chưa có phần đáp ứng đúng trách nhiệm. Phần dùng chung đặt tại folder dùng chung; phần đặc thù giữ trong feature.
6. Khi hoàn thành, nêu ngắn phần đã tái sử dụng và lý do tạo phần mới nếu có.

Không sao chép rồi sửa tên component/utils để làm chức năng mới. Không ép các chức năng khác bản chất vào abstraction quá nhiều tùy chọn chỉ để dùng chung.

## Form luôn dùng React Hook Form và Zod

- Mọi form nhập liệu FE dùng `react-hook-form` và schema Zod kết nối qua `@hookform/resolvers/zod`.
- Luôn có validation phù hợp yêu cầu: required, độ dài, kiểu, khoảng giá trị và kiểm tra chéo trường khi có quy tắc đó.
- Suy ra type form từ schema khi phù hợp; validation messages lấy từ messages/constants đã đặt tên.
- Không triển khai lại state/validation của form bằng bộ useState hoặc submit bỏ qua schema.
- Không lặp lại quy tắc schema trong từng input. Component form dùng chung phải tương thích với React Hook Form; MUI controlled input dùng Controller/useController khi cần.
- Các giới hạn nghiệp vụ chưa chốt phải được làm rõ, không tự bịa giá trị để hoàn thành validation.
- Backend vẫn validation lại dữ liệu và quyền. Kiểm tra async như lịch trống phải được xác minh tại server khi lưu.

## Không magic number hoặc magic string

Giá trị mang ý nghĩa nghiệp vụ, cấu hình hoặc giao thức phải có tên và nguồn rõ ràng; không rải literal trong điều kiện, phép tính, schema hoặc handler.

| Giá trị | Vị trí phù hợp |
| --- | --- |
| Mã trạng thái, permission, loại sự kiện | Named constants / enum hoặc typed constant map |
| Route, API path, query key | Constants hoặc route/API definitions tập trung theo phạm vi |
| Timeout, page size, retry limit | Config/default có tên, override khi cần |
| Giới hạn validation | Constants theo feature hoặc metadata từ server |
| Thông báo lỗi, nhãn UI | Messages/labels có tên hoặc tài nguyên i18n |
| Màu, khoảng cách, font | MUI Theme và SCSS tokens |
| Chuỗi định dạng ngày và quy đổi đơn vị | Constants có tên hoặc utility chuyên trách |

Dùng `src/constants` cho phần dùng chung; `features/<feature>/constants` cho phần riêng. Backend đặt constants trong module sở hữu hoặc dùng framework constants/options cho HTTP/configuration. Không tạo một file constants khổng lồ chứa mọi domain.

Ví dụ: dùng `AppointmentStatus.Confirmed` thay chuỗi trạng thái trong phép so sánh; dùng `PaginationDefaults.PageSize` thay số trang mặc định vô danh. Giá trị khởi tạo một named constant và literal có ý nghĩa cú pháp hiển nhiên không phải magic value. Không thay mọi số 0/1 hoặc key cấu trúc dữ liệu bằng hằng số vô nghĩa.

Giá trị tenant cấu hình được hoặc dữ liệu danh mục như nguồn khách, phương thức thanh toán, mã lương và role tùy chỉnh phải lấy từ backend; không đóng cứng thành enum/constants FE. Permission identifiers kỹ thuật có thể là constants nhưng role name không được dùng làm điều kiện phân quyền.

## Kiểm tra trước khi hoàn thành

- Đúng folder và chiều phụ thuộc đã quy định.
- Đã tìm và tái sử dụng component/utils hiện có.
- Form dùng React Hook Form + Zod và hiển thị lỗi phù hợp.
- Không có magic values mang ý nghĩa nghiệp vụ/cấu hình.
- SCSS thường, class có phạm vi tên rõ ràng; không CSS Modules.
- Chạy kiểm tra type/lint/build và test phù hợp với phần thay đổi khi source/tooling đã tồn tại.
