export const system = {
  applicationName: 'SalonOS',
  rootElementId: 'root',
  rootElementRequired: 'Root element is missing.',
  apiTimeoutMs: 10_000,
  emptyApiBaseUrl: '',
  readinessPath: '/health/ready',
  healthyStatus: 'healthy',
} as const

export const startupMessages = {
  title: 'Bộ khung SalonOS',
  description: 'Nền tảng quản lý doanh nghiệp và chi nhánh salon.',
  architecture: 'React · ASP.NET Core 10 · PostgreSQL',
  pending: 'Đang kiểm tra kết nối backend và database…',
  ready: 'Backend và database đã kết nối.',
  unavailable: 'Backend hoặc database chưa sẵn sàng. Kiểm tra cấu hình và dịch vụ đang chạy.',
  retry: 'Kiểm tra lại',
  scope: 'Đây là bộ khung kỹ thuật. Chưa triển khai đăng nhập hoặc các chức năng nghiệp vụ.',
} as const

export const serviceStates = {
  pending: 'pending',
  ready: 'ready',
  unavailable: 'unavailable',
} as const
