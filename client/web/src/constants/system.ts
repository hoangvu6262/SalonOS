export const system = {
  applicationName: 'SalonOS',
  rootElementId: 'root',
  rootElementRequired: 'Root element is missing.',
  apiTimeoutMs: 10_000,
  emptyApiBaseUrl: '',
  readinessPath: '/health/ready',
  statusPath: '/status',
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
} as const

export const serviceStates = {
  pending: 'pending',
  ready: 'ready',
  unavailable: 'unavailable',
} as const
