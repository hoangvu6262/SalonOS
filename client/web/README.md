# SalonOS Web

React + TypeScript + Vite, MUI, Axios, React Hook Form, Zod, FullCalendar và Sass. Dependency được khóa trong package-lock.json. Các thư viện form/lịch đã khai báo cho feature sau; chưa tạo form hoặc lịch nghiệp vụ giả.

## Chạy

Từ folder này: `npm ci`, `npm run dev`. API mặc định ở localhost:5023; Vite ở localhost:3000. Cấu hình mẫu trong `.env.example`.

## Quy tắc

- Component chung: src/components; utils chung: src/utils.
- Trước feature phải tìm component/utils sẵn có, chỉ tạo mới khi chưa phù hợp.
- Mọi form bắt buộc React Hook Form + Zod qua zodResolver.
- Dùng src/api/client.ts cho HTTP; không gọi fetch hoặc tạo Axios client riêng trong feature.
- SCSS thường, không CSS Modules. Theme và constants giữ giá trị có tên, không magic values.
- FullCalendar chỉ khai báo plugin standard; chưa sử dụng Premium hoặc mua license.

Kiểm tra `npm run typecheck`, `npm run lint`, `npm run build`.

[Chi tiết cấu trúc](../../docs/tech/project-structure.md) và [coding conventions](../../docs/tech/coding-conventions.md).
