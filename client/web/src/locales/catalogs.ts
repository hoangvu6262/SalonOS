import { administrationMessages, errorMessage } from '@/locales/administration'

export const catalogMessages = {
    ...administrationMessages,
    paymentMethods: { en: 'Payment methods', vi: 'Phương thức thanh toán' },
    customerSources: { en: 'Customer sources', vi: 'Nguồn khách hàng' },
    addPayment: { en: 'Add payment method', vi: 'Thêm phương thức thanh toán' },
    addSource: { en: 'Add customer source', vi: 'Thêm nguồn khách hàng' },
    editPayment: { en: 'Edit payment method', vi: 'Sửa phương thức thanh toán' },
    editSource: { en: 'Edit customer source', vi: 'Sửa nguồn khách hàng' },
    name: { en: 'Name', vi: 'Tên' },
    note: { en: 'Note', vi: 'Ghi chú' },
    percentage: { en: 'Percentage (%)', vi: 'Tỷ lệ (%)' },
    fixedFee: { en: 'Fixed fee', vi: 'Phí cố định' },
    currency: { en: 'Currency', vi: 'Tiền tệ' },
    inactive: { en: 'Inactive', vi: 'Ngừng sử dụng' },
    deactivate: { en: 'Deactivate', vi: 'Ngừng sử dụng' },
    reactivate: { en: 'Reactivate', vi: 'Kích hoạt lại' },
    stopUsing: {
        en: 'Hide “{name}” from new selections in all branches? Existing references will remain available.',
        vi: 'Ẩn “{name}” khỏi lựa chọn mới ở mọi chi nhánh? Các bản ghi cũ vẫn giữ mục này.',
    },
    startUsing: {
        en: 'Make “{name}” available again in all branches?',
        vi: 'Cho phép chọn lại “{name}” ở mọi chi nhánh?',
    },
    emptyPayments: { en: 'No payment methods yet.', vi: 'Chưa có phương thức thanh toán.' },
    emptySources: { en: 'No customer sources yet.', vi: 'Chưa có nguồn khách hàng.' },
    noMatches: { en: 'No matching entries.', vi: 'Không tìm thấy mục phù hợp.' },
    searchLabel: { en: 'Search by name or note', vi: 'Tìm theo tên hoặc ghi chú' },
    search: { en: 'Search', vi: 'Tìm kiếm' },
    clear: { en: 'Clear search', vi: 'Xóa bộ lọc' },
    required: { en: 'Enter a name.', vi: 'Vui lòng nhập tên.' },
    tooLong: { en: 'This value is too long.', vi: 'Giá trị quá dài.' },
    invalidPercent: {
        en: 'Enter 0 to 100 with up to four decimal places.',
        vi: 'Nhập từ 0 đến 100 với tối đa 4 chữ số thập phân.',
    },
    invalidAmount: {
        en: 'Enter a nonnegative amount with up to 15 whole and 4 decimal digits.',
        vi: 'Nhập số không âm với tối đa 15 chữ số nguyên và 4 chữ số thập phân.',
    },
    invalidCurrency: { en: 'Enter a three-letter currency code.', vi: 'Nhập mã tiền tệ gồm 3 chữ cái.' },
    duplicate: { en: 'This name is already in use.', vi: 'Tên này đã được sử dụng.' },
} as const
export type CatalogMessage = keyof typeof catalogMessages
const errors: Record<string, CatalogMessage> = {
    'catalogs.name_required': 'required',
    'catalogs.name_length': 'tooLong',
    'catalogs.note_length': 'tooLong',
    'catalogs.invalid_percent': 'invalidPercent',
    'catalogs.invalid_amount': 'invalidAmount',
    'catalogs.invalid_currency': 'invalidCurrency',
    'catalogs.duplicate_name': 'duplicate',
    'catalogs.stale_version': 'stale',
    'catalogs.invalid_state': 'stale',
    'catalogs.validation': 'invalid',
    'catalogs.not_found': 'notFound',
    'authorization.feature_disabled': 'denied',
}
export function catalogError(code: string): CatalogMessage {
    return Object.hasOwn(errors, code) ? errors[code] : errorMessage(code)
}
