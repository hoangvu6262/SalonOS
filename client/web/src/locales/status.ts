import type { Language } from '@/locales/languages'

export const startup = {
    vi: {
        title: 'Bộ khung SalonOS',
        description: 'Nền tảng quản lý doanh nghiệp và chi nhánh salon.',
        architecture: 'React · ASP.NET Core 10 · PostgreSQL',
        pending: 'Đang kiểm tra kết nối…',
        ready: 'Máy chủ và cơ sở dữ liệu đã kết nối.',
        unavailable: 'Không thể kết nối.',
        retry: 'Kiểm tra lại',
    },
    en: {
        title: 'SalonOS foundation',
        description: 'Manage your salon business and branches.',
        architecture: 'React · ASP.NET Core 10 · PostgreSQL',
        pending: 'Checking the connection…',
        ready: 'Server and database connected.',
        unavailable: 'Connection unavailable.',
        retry: 'Check again',
    },
} satisfies Record<
    Language,
    Record<'title' | 'description' | 'architecture' | 'pending' | 'ready' | 'unavailable' | 'retry', string>
>
