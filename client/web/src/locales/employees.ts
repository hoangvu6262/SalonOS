export const employeeMessages = {
    en: {
        title: 'Employees', summary: 'Manage employee accounts, branches and payroll assignments in {organization}.',
        create: 'Add employee', search: 'Search employees', searchAction: 'Search', code: 'Employee code',
        employee: 'Employee', contact: 'Contact', branches: 'Branches', status: 'Status', active: 'Active',
        terminated: 'Terminated', empty: 'No employees yet.', noMatches: 'No employees match this search.',
        email: 'Email', fullName: 'Full name', phone: 'Phone', startDate: 'Start date', branch: 'Branch',
        payrollCode: 'Payroll code', travelAllowance: 'Monthly travel allowance', cancel: 'Cancel', save: 'Create',
        close: 'Close', invitation: 'Invitation created', invitationHelp: 'Copy this token now. It is shown only once.',
        copy: 'Copy token', copied: 'Copied', loading: 'Loading…', retry: 'Try again', error: 'Could not load employees.',
        required: 'This field is required.', emailInvalid: 'Enter a valid email.', tooLong: 'The value is too long.',
        amountInvalid: 'Enter a valid non-negative amount.', createFailed: 'Could not create the employee.',
    },
    vi: {
        title: 'Nhân viên', summary: 'Quản lý tài khoản, chi nhánh và mã lương của nhân viên tại {organization}.',
        create: 'Thêm nhân viên', search: 'Tìm nhân viên', searchAction: 'Tìm kiếm', code: 'Mã nhân viên',
        employee: 'Nhân viên', contact: 'Liên hệ', branches: 'Chi nhánh', status: 'Trạng thái', active: 'Đang làm',
        terminated: 'Đã nghỉ', empty: 'Chưa có nhân viên.', noMatches: 'Không tìm thấy nhân viên phù hợp.',
        email: 'Email', fullName: 'Họ và tên', phone: 'Số điện thoại', startDate: 'Ngày bắt đầu', branch: 'Chi nhánh',
        payrollCode: 'Mã lương', travelAllowance: 'Phụ cấp đi lại hàng tháng', cancel: 'Hủy', save: 'Tạo nhân viên',
        close: 'Đóng', invitation: 'Đã tạo lời mời', invitationHelp: 'Hãy sao chép token ngay. Token chỉ hiển thị một lần.',
        copy: 'Sao chép token', copied: 'Đã sao chép', loading: 'Đang tải…', retry: 'Thử lại', error: 'Không thể tải nhân viên.',
        required: 'Trường này là bắt buộc.', emailInvalid: 'Email không hợp lệ.', tooLong: 'Giá trị quá dài.',
        amountInvalid: 'Nhập số tiền không âm hợp lệ.', createFailed: 'Không thể tạo nhân viên.',
    },
} as const

export type EmployeeMessage = keyof (typeof employeeMessages)['en']
