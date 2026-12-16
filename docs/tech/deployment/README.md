# Docker, production và AWS

## Local

Dùng Docker và Docker Compose cho API, database và các dịch vụ cần thiết. FE có thể chạy Vite trên máy để phát triển nhanh hoặc trong container; đã có compose.yaml và Dockerfile trong docker/.

Có healthcheck và volume database. Cấu hình đi qua biến môi trường; commit `.env.example`, không commit secrets. Frontend build không được chứa secrets vì mọi biến được nhúng vào JS đều có thể đọc được từ trình duyệt.

## Production ban đầu — đề xuất

| Thành phần | Cách triển khai |
| --- | --- |
| React SPA | Build file tĩnh, phục vụ qua hosting/CDN có fallback cho route SPA |
| ASP.NET Core API | Docker trên một server, có reverse proxy/HTTPS |
| PostgreSQL | Ưu tiên dịch vụ quản lý riêng, trong mạng riêng |
| Upload | Object storage hoặc kho file bền vững, tách khỏi container |
| Worker | Ban đầu cùng API nếu đáp ứng nhu cầu; trạng thái công việc trong database |

Compose phù hợp vận hành một server ban đầu; không tự cung cấp khả năng chịu lỗi nhiều máy. Server hỏng có thể gây gián đoạn. Deployment cần SQL migrator riêng có kiểm soát (Database First), healthcheck, backup đã thử restore, log/cảnh báo và phương án rollback ứng dụng tương thích schema.

## AWS tương lai — bản đồ dịch vụ đề xuất

| Thành phần | Dịch vụ |
| --- | --- |
| React | S3 private + CloudFront, cấu hình truy cập origin và SPA routes |
| Docker image | ECR |
| API / worker | ECS trên Fargate |
| HTTP/HTTPS và kết nối realtime | Application Load Balancer |
| PostgreSQL | RDS for PostgreSQL |
| Ảnh, hóa đơn, file đính kèm | S3 với kiểm soát truy cập phù hợp |
| Secrets | Secrets Manager |
| Log, metrics, cảnh báo | CloudWatch |

Đây là hướng kiến trúc, chưa phê duyệt tài nguyên, region, ngân sách hoặc tạo dịch vụ AWS nào. Chưa cần Kubernetes. Chi phí cần ước tính theo số instance, database, load balancer, network và lưu trữ thực tế.

## Nguyên tắc để chuyển dễ

- Tái sử dụng Docker image, đổi cấu hình deployment; Compose không tự chuyển thành ECS task/service.
- Không lưu file, session hoặc trạng thái công việc chỉ trong bộ nhớ/ổ đĩa container.
- Tách API và worker bằng cấu hình/process khi cần; tác vụ bền vững và chống xử lý trùng.
- SignalR nhiều replica cần thiết kế chia sẻ thông báo và routing; ALB hỗ trợ WebSocket nhưng điều đó chưa đủ để giải quyết scale-out SignalR.
- Kiểm tra phiên bản PostgreSQL, extension, SQL migration và restore khi chuyển RDS; Docker không tự di chuyển dữ liệu.
- Có kế hoạch sao chép dữ liệu, kiểm chứng, cutover và rollback; không hứa chuyển mà không có downtime trước khi thiết kế.
- Gmail API/Google Pub/Sub vẫn ở phía Google; AWS backend có thể nhận webhook và đọc Gmail sau khi cấu hình xác thực, mạng và OAuth phù hợp.

## Tham khảo

- [AWS containerized web architecture](https://docs.aws.amazon.com/solutions/building-a-containerized-and-scalable-web-application-on-aws/)
- [ECS Fargate](https://docs.aws.amazon.com/AmazonECS/latest/developerguide/AWS_Fargate.html)
- [Application Load Balancer listeners / WebSocket](https://docs.aws.amazon.com/elasticloadbalancing/latest/application/load-balancer-listeners.html)
