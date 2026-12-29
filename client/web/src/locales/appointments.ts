import type { AppointmentStatus, UnavailableReason } from '@/api/appointments'
import type { Language } from '@/locales/languages'

type AppointmentLocale = {
    title: string
    subtitle: string
    branchTimeNote: (timeZone: string) => string
    shortDays: string[]
    views: { calendar: string; list: string; day: string; week: string; month: string; today: string }
    filters: {
        fromDate: string
        toDate: string
        employee: string
        allEmployees: string
        unassignedOnly: string
        includeCancelled: string
        apply: string
        title: string
        reset: string
    }
    actions: {
        newAppointment: string
        openEditor: string
        assignNow: string
        refresh: string
        close: string
        save: string
        create: string
        reschedule: string
        assign: string
        confirm: string
        cancelAppointment: string
        reloadLatest: string
    }
    queue: { title: string; empty: string; count: (n: number) => string; helper: string }
    table: {
        label: string
        time: string
        customer: string
        services: string
        employee: string
        status: string
        actions: string
        unassigned: string
        empty: string
        rowsPerPage: string
    }
    statuses: Record<AppointmentStatus, string>
    reasons: Record<UnavailableReason, string> & { fallback: string }
    editor: {
        createTitle: string
        editTitle: string
        customerModeExisting: string
        customerModeNew: string
        customer: string
        customerFullName: string
        customerPhone: string
        customerEmail: string
        services: string
        date: string
        startTime: string
        endTime: string
        endTimeHint: string
        employee: string
        leaveUnassigned: string
        chooseEmployee: string
        noUnassignedPlace: string
        confirmNow: string
        notes: string
        checkingAvailability: string
        eligibleHeading: string
        noEligibleEmployees: string
        unavailableHeading: string
        durationSummary: (duration: number, cleanup: number) => string
        sections: { details: string; reschedule: string; assign: string; cancel: string; history: string }
        cancelReason: string
        cancelHint: string
        readOnlyNotice: string
        noHistory: string
        customerLockedNotice: string
        singleEligibleHint: string
    }
    historyEvents: Record<string, string>
    validation: {
        customerRequired: string
        customerNameRequired: string
        contactRequired: string
        servicesRequired: string
        dateRequired: string
        timeRequired: string
        endAfterStart: string
        employeeRequired: string
        notesTooLong: string
        reasonTooLong: string
        invalidDateRange: string
    }
    feedback: {
        created: string
        moved: string
        assigned: string
        confirmed: string
        cancelled: string
        loadFailed: string
        moveFailed: string
    }
    errors: Record<string, string> & { fallback: string }
}

export const appointmentMessages: Record<Language, AppointmentLocale> = {
    en: {
        title: 'Appointments',
        subtitle: 'Schedule, assign, and review branch bookings in branch local time.',
        branchTimeNote: tz => `Branch time: ${tz}`,
        shortDays: ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'],
        views: { calendar: 'Calendar', list: 'List', day: 'Day', week: 'Week', month: 'Month', today: 'Today' },
        filters: {
            fromDate: 'From date',
            toDate: 'To date',
            employee: 'Employee',
            allEmployees: 'All employees',
            unassignedOnly: 'Unassigned only',
            includeCancelled: 'Include cancelled',
            apply: 'Apply',
            title: 'Filters',
            reset: 'Reset',
        },
        actions: {
            newAppointment: 'New appointment',
            openEditor: 'Open',
            assignNow: 'Assign',
            refresh: 'Refresh',
            close: 'Close',
            save: 'Save',
            create: 'Create appointment',
            reschedule: 'Save schedule',
            assign: 'Assign employee',
            confirm: 'Confirm appointment',
            cancelAppointment: 'Cancel appointment',
            reloadLatest: 'Reload latest',
        },
        queue: {
            title: 'Unassigned queue',
            empty: 'No unassigned bookings waiting.',
            count: n => `${n} waiting`,
            helper: 'Choose an eligible employee explicitly before confirming.',
        },
        table: {
            label: 'Branch appointments',
            time: 'Time',
            customer: 'Customer',
            services: 'Services',
            employee: 'Employee',
            status: 'Status',
            actions: 'Actions',
            unassigned: 'Unassigned',
            empty: 'No appointments match the current filters.',
            rowsPerPage: 'Rows per page',
        },
        statuses: {
            pending_assignment: 'Pending assignment',
            pending_confirmation: 'Pending confirmation',
            confirmed: 'Confirmed',
            cancelled: 'Cancelled',
        },
        reasons: {
            not_qualified: 'Not qualified for selected services',
            outside_working_hours: 'Outside working hours',
            slot_conflict: 'Overlaps another appointment',
            hold_conflict: 'Needed to cover a pending hold',
            fallback: 'Unavailable for this slot',
        },
        editor: {
            createTitle: 'New appointment',
            editTitle: 'Appointment details',
            customerModeExisting: 'Existing customer',
            customerModeNew: 'New customer',
            customer: 'Customer',
            customerFullName: 'Customer full name',
            customerPhone: 'Phone',
            customerEmail: 'Email',
            services: 'Services',
            date: 'Date',
            startTime: 'Start time',
            endTime: 'End time (optional)',
            endTimeHint: 'Leave blank to calculate from services.',
            employee: 'Employee',
            leaveUnassigned: 'Leave unassigned (hold one eligible place)',
            chooseEmployee: 'Choose an eligible employee',
            noUnassignedPlace: 'No unassigned capacity remains for this time slot.',
            confirmNow: 'Confirm immediately',
            notes: 'Notes',
            checkingAvailability: 'Checking branch availability…',
            eligibleHeading: 'Eligible employees',
            noEligibleEmployees: 'No employees are available for this time slot.',
            unavailableHeading: 'Unavailable employees',
            durationSummary: (duration, cleanup) =>
                cleanup > 0 ? `${duration} min service + ${cleanup} min cleanup` : `${duration} min service`,
            sections: {
                details: 'Summary',
                reschedule: 'Reschedule',
                assign: 'Assign employee',
                cancel: 'Cancel',
                history: 'Decision history',
            },
            cancelReason: 'Cancellation reason (optional)',
            cancelHint: 'Cancelling frees the slot and keeps the decision history.',
            readOnlyNotice: 'Read-only access: you can view details but cannot modify this appointment.',
            noHistory: 'No history recorded yet.',
            customerLockedNotice: 'Customer cannot be changed after booking creation.',
            singleEligibleHint: 'Only one employee qualifies — select them explicitly to confirm assignment.',
        },
        historyEvents: {
            created: 'Created',
            rescheduled: 'Rescheduled',
            assigned: 'Assigned',
            confirmed: 'Confirmed',
            cancelled: 'Cancelled',
        },
        validation: {
            customerRequired: 'Select a customer.',
            customerNameRequired: 'Enter the customer name.',
            contactRequired: 'Provide a phone number or email.',
            servicesRequired: 'Select at least one service.',
            dateRequired: 'Choose a date.',
            timeRequired: 'Enter a valid time (HH:MM).',
            endAfterStart: 'End time must be after start time.',
            employeeRequired: 'Choose an eligible employee.',
            notesTooLong: 'Notes cannot exceed 2000 characters.',
            reasonTooLong: 'Reason cannot exceed 500 characters.',
            invalidDateRange: 'Start date must be on or before end date.',
        },
        feedback: {
            created: 'Appointment created.',
            moved: 'Appointment rescheduled.',
            assigned: 'Employee assigned.',
            confirmed: 'Appointment confirmed.',
            cancelled: 'Appointment cancelled.',
            loadFailed: 'Could not load appointments.',
            moveFailed: 'Could not move appointment. Original slot restored.',
        },
        errors: {
            'appointments.slot_unavailable': 'That employee already has an overlapping booking.',
            'appointments.no_place_available': 'No eligible capacity remains for this time slot.',
            'appointments.employee_unavailable': 'The selected employee is not eligible for this time slot.',
            'appointments.invalid_end': 'End time must be a valid branch time after start time.',
            'appointments.invalid_status': 'This action is not allowed for the current appointment status.',
            'appointments.stale_version': 'This appointment was changed by someone else. Reload and try again.',
            'appointments.customer_conflict': 'Phone and email match different customer profiles.',
            'appointments.capacity_check_too_large': 'Too many overlapping holds to check safely.',
            'appointments.invalid_date_range': 'Start date must be on or before end date.',
            'appointments.date_range_too_large': 'Selected date range is too wide.',
            missing_duration: 'Selected services have no default duration. Enter an end time.',
            invalid_local_time: 'The chosen branch local time is invalid or ambiguous.',
            unavailable_service: 'One or more selected services are unavailable at this branch.',
            'authorization.permission_denied': 'You do not have permission to perform this action.',
            'authorization.feature_disabled': 'Appointments or a required dependency feature is disabled.',
            fallback: 'Could not complete the appointment request.',
        },
    },
    vi: {
        title: 'Lịch hẹn',
        subtitle: 'Đặt lịch, phân công và duyệt lịch hẹn theo giờ địa phương của chi nhánh.',
        branchTimeNote: tz => `Giờ chi nhánh: ${tz}`,
        shortDays: ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'],
        views: { calendar: 'Lịch', list: 'Danh sách', day: 'Ngày', week: 'Tuần', month: 'Tháng', today: 'Hôm nay' },
        filters: {
            fromDate: 'Từ ngày',
            toDate: 'Đến ngày',
            employee: 'Nhân viên',
            allEmployees: 'Tất cả nhân viên',
            unassignedOnly: 'Chỉ chưa phân công',
            includeCancelled: 'Hiện lịch đã hủy',
            apply: 'Áp dụng',
            title: 'Bộ lọc',
            reset: 'Đặt lại',
        },
        actions: {
            newAppointment: 'Tạo lịch hẹn',
            openEditor: 'Mở',
            assignNow: 'Phân công',
            refresh: 'Làm mới',
            close: 'Đóng',
            save: 'Lưu',
            create: 'Tạo lịch hẹn',
            reschedule: 'Lưu giờ mới',
            assign: 'Phân công nhân viên',
            confirm: 'Xác nhận lịch hẹn',
            cancelAppointment: 'Hủy lịch hẹn',
            reloadLatest: 'Tải bản mới nhất',
        },
        queue: {
            title: 'Chờ phân công',
            empty: 'Không có lịch hẹn nào đang chờ phân công.',
            count: n => `${n} đang chờ`,
            helper: 'Chọn rõ nhân viên đủ điều kiện trước khi xác nhận.',
        },
        table: {
            label: 'Danh sách lịch hẹn chi nhánh',
            time: 'Thời gian',
            customer: 'Khách hàng',
            services: 'Dịch vụ',
            employee: 'Nhân viên',
            status: 'Trạng thái',
            actions: 'Thao tác',
            unassigned: 'Chưa phân công',
            empty: 'Không có lịch hẹn nào khớp bộ lọc hiện tại.',
            rowsPerPage: 'Số dòng mỗi trang',
        },
        statuses: {
            pending_assignment: 'Chờ phân công',
            pending_confirmation: 'Chờ xác nhận',
            confirmed: 'Đã xác nhận',
            cancelled: 'Đã hủy',
        },
        reasons: {
            not_qualified: 'Chưa có kỹ năng cho dịch vụ đã chọn',
            outside_working_hours: 'Ngoài khung giờ làm việc',
            slot_conflict: 'Trùng lịch hẹn khác',
            hold_conflict: 'Cần giữ chỗ cho lịch chờ phân công',
            fallback: 'Không khả dụng trong khung giờ này',
        },
        editor: {
            createTitle: 'Tạo lịch hẹn mới',
            editTitle: 'Chi tiết lịch hẹn',
            customerModeExisting: 'Khách hàng sẵn có',
            customerModeNew: 'Khách hàng mới',
            customer: 'Khách hàng',
            customerFullName: 'Họ tên khách hàng',
            customerPhone: 'Số điện thoại',
            customerEmail: 'Email',
            services: 'Dịch vụ',
            date: 'Ngày',
            startTime: 'Giờ bắt đầu',
            endTime: 'Giờ kết thúc (tùy chọn)',
            endTimeHint: 'Để trống để tự tính theo thời lượng dịch vụ.',
            employee: 'Nhân viên',
            leaveUnassigned: 'Để chưa phân công (giữ 1 suất đủ điều kiện)',
            chooseEmployee: 'Chọn nhân viên đủ điều kiện',
            noUnassignedPlace: 'Không còn suất trống chưa phân công trong khung giờ này.',
            confirmNow: 'Xác nhận ngay',
            notes: 'Ghi chú',
            checkingAvailability: 'Đang kiểm tra lịch trống của chi nhánh…',
            eligibleHeading: 'Nhân viên khả dụng',
            noEligibleEmployees: 'Không có nhân viên nào khả dụng trong khung giờ này.',
            unavailableHeading: 'Nhân viên không khả dụng',
            durationSummary: (duration, cleanup) =>
                cleanup > 0 ? `${duration} phút dịch vụ + ${cleanup} phút dọn dẹp` : `${duration} phút dịch vụ`,
            sections: {
                details: 'Thông tin',
                reschedule: 'Đổi lịch',
                assign: 'Phân công',
                cancel: 'Hủy lịch',
                history: 'Lịch sử thay đổi',
            },
            cancelReason: 'Lý do hủy (tùy chọn)',
            cancelHint: 'Hủy lịch sẽ giải phóng khung giờ và lưu lại lịch sử.',
            readOnlyNotice: 'Quyền chỉ xem: bạn có thể xem chi tiết nhưng không thể thay đổi lịch hẹn này.',
            noHistory: 'Chưa có lịch sử thay đổi.',
            customerLockedNotice: 'Không thể thay đổi khách hàng sau khi đã tạo lịch hẹn.',
            singleEligibleHint: 'Chỉ có 1 nhân viên đủ điều kiện — hãy chọn trực tiếp để xác nhận phân công.',
        },
        historyEvents: {
            created: 'Đã tạo',
            rescheduled: 'Đã đổi giờ',
            assigned: 'Đã phân công',
            confirmed: 'Đã xác nhận',
            cancelled: 'Đã hủy',
        },
        validation: {
            customerRequired: 'Vui lòng chọn khách hàng.',
            customerNameRequired: 'Vui lòng nhập tên khách hàng.',
            contactRequired: 'Vui lòng nhập số điện thoại hoặc email.',
            servicesRequired: 'Vui lòng chọn ít nhất một dịch vụ.',
            dateRequired: 'Vui lòng chọn ngày.',
            timeRequired: 'Vui lòng nhập giờ hợp lệ (HH:MM).',
            endAfterStart: 'Giờ kết thúc phải sau giờ bắt đầu.',
            employeeRequired: 'Vui lòng chọn nhân viên đủ điều kiện.',
            notesTooLong: 'Ghi chú không được vượt quá 2000 ký tự.',
            reasonTooLong: 'Lý do không được vượt quá 500 ký tự.',
            invalidDateRange: 'Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.',
        },
        feedback: {
            created: 'Đã tạo lịch hẹn.',
            moved: 'Đã đổi giờ lịch hẹn.',
            assigned: 'Đã phân công nhân viên.',
            confirmed: 'Đã xác nhận lịch hẹn.',
            cancelled: 'Đã hủy lịch hẹn.',
            loadFailed: 'Không thể tải danh sách lịch hẹn.',
            moveFailed: 'Không thể đổi giờ lịch hẹn. Đã khôi phục khung giờ cũ.',
        },
        errors: {
            'appointments.slot_unavailable': 'Nhân viên này đã có lịch hẹn trùng giờ.',
            'appointments.no_place_available': 'Không còn suất trống nào cho khung giờ này.',
            'appointments.employee_unavailable': 'Nhân viên đã chọn không đủ điều kiện cho khung giờ này.',
            'appointments.invalid_end': 'Giờ kết thúc phải hợp lệ theo giờ chi nhánh và sau giờ bắt đầu.',
            'appointments.invalid_status': 'Không thể thực hiện thao tác này ở trạng thái hiện tại.',
            'appointments.stale_version': 'Lịch hẹn vừa được người khác cập nhật. Hãy tải lại và thử lại.',
            'appointments.customer_conflict': 'Số điện thoại và email khớp với hai khách hàng khác nhau.',
            'appointments.capacity_check_too_large': 'Quá nhiều lịch chờ trùng nhau để kiểm tra an toàn.',
            'appointments.invalid_date_range': 'Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.',
            'appointments.date_range_too_large': 'Khoảng ngày đã chọn quá dài.',
            missing_duration: 'Dịch vụ đã chọn chưa có thời lượng mặc định. Vui lòng nhập giờ kết thúc.',
            invalid_local_time: 'Giờ chi nhánh đã chọn không hợp lệ hoặc bị trùng do đổi giờ mùa hè.',
            unavailable_service: 'Một hoặc nhiều dịch vụ không khả dụng tại chi nhánh này.',
            'authorization.permission_denied': 'Bạn không có quyền thực hiện thao tác này.',
            'authorization.feature_disabled': 'Tính năng Lịch hẹn hoặc tính năng phụ thuộc đang bị tắt.',
            fallback: 'Không thể hoàn thành yêu cầu lịch hẹn.',
        },
    },
}
