# Frontend

## Bộ thư viện

React + TypeScript + Vite là nền tảng đề xuất. Các thư viện người dùng yêu cầu: React Hook Form, Zod, Axios, FullCalendar, MUI và SCSS thông thường.

| Nhóm | Thư viện / package |
| --- | --- |
| Form | react-hook-form, @hookform/resolvers, zod |
| HTTP | axios |
| UI | @mui/material; @mui/icons-material nếu dùng icon |
| MUI styling mặc định | @emotion/react, @emotion/styled |
| SCSS | sass |
| Lịch | FullCalendar React integration và plugin tương thích với phiên bản được chọn |

Không khóa tên plugin lịch theo một major trước khi chọn phiên bản. Không tự thêm thư viện state, routing hoặc data grid trả phí khi chưa có nhu cầu.

## Form và dữ liệu

- **Bắt buộc:** mọi form dùng React Hook Form và luôn validation bằng Zod qua zodResolver. Quy tắc này không phải lựa chọn tùy từng feature.
- Với input MUI dạng controlled, dùng Controller/useController khi cần; hiển thị lỗi thống nhất bằng helper text.
- Giữ quy tắc validation form trong schema; backend kiểm tra lại dữ liệu, quyền và quy tắc nghiệp vụ.
- Zod FE không thay thế validation .NET, không coi dữ liệu từ server hoặc email là luôn hợp lệ.
- Ngăn gửi lặp khi đang lưu; giữ dữ liệu nhập khi server báo lỗi; ánh xạ lỗi trường từ API.

## Gọi API

Dùng một Axios instance chung cho base URL, timeout và chuẩn hóa lỗi. Hàm API theo feature; component không tự tạo client riêng.

Cơ chế cookie/token, refresh và chống CSRF chưa chốt. Không mặc định lưu token trong localStorage. Thay đổi doanh nghiệp/chi nhánh phải xóa dữ liệu hiển thị hoặc cache thuộc ngữ cảnh cũ; server xác minh phạm vi cho mọi request. Không retry mù các thao tác tạo lịch, duyệt lương hoặc thanh toán.

## MUI và SCSS

- Dùng MUI Theme làm nguồn cho màu, font, spacing và override component dùng chung.
- Viết `.scss`, import trực tiếp; không tạo `.module.scss` và không dùng CSS Modules.
- SCSS xử lý bố cục và style riêng theo trang/component; class có tiền tố rõ như `.appointments-page` hoặc `.customer-form`.
- Tránh selector toàn cục như `button`, `.title` làm thay đổi trang khác. Không nhắm vào class hash do MUI sinh ra.
- Cấu hình thứ tự style phù hợp khi SCSS cần override MUI, dựa trên hướng dẫn của phiên bản đã chọn. Hạn chế `!important`.
- MUI mặc định dùng Emotion; yêu cầu SCSS không có nghĩa phải loại Emotion khỏi dependency của MUI.

## FullCalendar

- Dùng lịch tháng/tuần/ngày và tương tác phù hợp nhu cầu đã chốt.
- Tải lịch theo khoảng ngày và chi nhánh đang chọn; hiển thị theo múi giờ chi nhánh.
- Khi kéo thả/đổi thời lượng, server kiểm tra quyền và xung đột trước khi xác nhận; rollback giao diện nếu lưu thất bại.
- Quyền và trạng thái lịch lấy từ server; không dựa vào thao tác UI để bảo vệ dữ liệu.
- Các view resource/timeline thuộc FullCalendar Premium. Nếu cần chia cột theo nhân viên hoặc tài nguyên, xác nhận view và điều kiện license trước khi triển khai thương mại. Chưa quyết định mua license.

## Kiểm thử và build đề xuất

Kiểm tra type/lint/build và các luồng form quan trọng; kiểm thử tích hợp hoặc end-to-end cho thay đổi chi nhánh, phân quyền, tạo/sửa lịch và xử lý xung đột. Công cụ kiểm thử cụ thể chưa chốt.

## Tham khảo

- [React Hook Form + Zod](https://react-hook-form.com/integrations/zod)
- [MUI interoperability](https://mui.com/material-ui/integrations/interoperability/)
- [MUI styling mặc định](https://mui.com/material-ui/integrations/styled-components/)
- [FullCalendar React](https://fullcalendar.io/docs/react)
- [FullCalendar Premium](https://fullcalendar.io/docs/premium)
- [FullCalendar license](https://fullcalendar.io/license)

## Cấu trúc và quy tắc bắt buộc

Component dùng chung đặt tại `client/web/src/components`, utils dùng chung tại `client/web/src/utils`. Trước mỗi chức năng phải tìm và đánh giá khả năng tái sử dụng; chỉ tạo mới khi chưa có phần phù hợp. Không dùng magic number/string; dùng constants, messages, config và theme theo phạm vi. Xem [coding conventions](../coding-conventions.md) và [cấu trúc dự án](../project-structure.md).
