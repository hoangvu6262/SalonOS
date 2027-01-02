import type { AppointmentStatus } from '@/api/appointments'
import { dateMessages } from '@/locales/date'
import type { Language } from '@/locales/languages'

type AppointmentLocale = {
    title: string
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
        retryBooking: string
        reloadLatest: string
    }
    reads: {
        employeesFailed: string
        queueFailed: string
        servicesFailed: string
        customersFailed: string
        noCustomers: string
        noServices: string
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
    editor: {
        uncertainBooking: (start: string) => string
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
        saveScheduleFirst: string
        assignedUnavailable: string
        discardChanges: string
        durationSummary: (duration: number, cleanup: number) => string
        sections: { details: string; cancel: string; history: string }
        cancelReason: string
        cancelHint: string
        readOnlyNotice: string
        noHistory: string
        singleEligibleHint: string
    }
    historyEvents: Record<string, string>
    validation: {
        customerRequired: string
        customerNameRequired: string
        contactRequired: string
        servicesRequired: string
        dateRequired: string
        invalidDate: string
        timeRequired: string
        endAfterStart: string
        notesTooLong: string
        reasonTooLong: string
        invalidDateRange: string
    }
    feedback: {
        reconciled: string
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
            retryBooking: 'Retry original booking',
            reloadLatest: 'Reload latest',
        },
        reads: {
            employeesFailed: 'Could not load the employee filter.',
            queueFailed: 'Could not load the unassigned queue.',
            servicesFailed: 'Could not load services.',
            customersFailed: 'Could not load customers.',
            noCustomers: 'No customers found.',
            noServices: 'No services available.',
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
        editor: {
            uncertainBooking: start =>
                `We couldn't confirm the booking for ${start}. Retry the original request to retrieve or create it. If you close this window, check the calendar before booking again.`,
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
            saveScheduleFirst: 'Save the new schedule before changing the employee.',
            assignedUnavailable: 'The assigned employee is unavailable. Choose another time or undo your changes.',
            discardChanges: 'Undo changes',
            durationSummary: (duration, cleanup) =>
                cleanup > 0 ? `${duration} min service + ${cleanup} min cleanup` : `${duration} min service`,
            sections: { details: 'Details', cancel: 'Cancel', history: 'Change history' },
            cancelReason: 'Cancellation reason (optional)',
            cancelHint: 'Cancelling frees the slot and keeps the decision history.',
            readOnlyNotice: 'Read-only access: you can view details but cannot modify this appointment.',
            noHistory: 'No history recorded yet.',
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
            invalidDate: dateMessages.en.invalidDate,
            timeRequired: 'Enter a valid time (HH:MM).',
            endAfterStart: 'End time must be after start time.',
            notesTooLong: 'Notes cannot exceed 2000 characters.',
            reasonTooLong: 'Reason cannot exceed 500 characters.',
            invalidDateRange: 'Start date must be on or before end date.',
        },
        feedback: {
            reconciled: 'Booking verified. Check the saved appointment details.',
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
            'appointments.source_unavailable': 'Choose an active booking source.',
            'work.cancellation_blocked': 'Submitted work prevents cancellation.',
            'work.conflict': 'The work has changed. Reload to continue.',
            'work.invalid': 'Check the method, amounts and currency.',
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
            reschedule: 'Lưu lịch hẹn',
            assign: 'Phân công nhân viên',
            confirm: 'Xác nhận lịch hẹn',
            cancelAppointment: 'Hủy lịch hẹn',
            retryBooking: 'Gửi lại yêu cầu ban đầu',
            reloadLatest: 'Tải bản mới nhất',
        },
        reads: {
            employeesFailed: 'Không thể tải bộ lọc nhân viên.',
            queueFailed: 'Không thể tải lịch hẹn chưa phân công.',
            servicesFailed: 'Không thể tải danh sách dịch vụ.',
            customersFailed: 'Không thể tải danh sách khách hàng.',
            noCustomers: 'Không tìm thấy khách hàng.',
            noServices: 'Không có dịch vụ khả dụng.',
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
        editor: {
            uncertainBooking: start =>
                `Chưa xác định được lịch hẹn lúc ${start} đã lưu hay chưa. Gửi lại yêu cầu ban đầu để xem lịch đã lưu hoặc tạo lịch nếu chưa có. Nếu đóng cửa sổ này, hãy kiểm tra lịch trước khi đặt lại.`,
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
            saveScheduleFirst: 'Lưu lịch mới trước khi đổi nhân viên.',
            assignedUnavailable: 'Nhân viên đang phụ trách không rảnh. Chọn giờ khác hoặc hoàn tác.',
            discardChanges: 'Hoàn tác',
            durationSummary: (duration, cleanup) =>
                cleanup > 0 ? `${duration} phút dịch vụ + ${cleanup} phút dọn dẹp` : `${duration} phút dịch vụ`,
            sections: { details: 'Thông tin', cancel: 'Hủy lịch', history: 'Lịch sử thay đổi' },
            cancelReason: 'Lý do hủy (tùy chọn)',
            cancelHint: 'Hủy lịch sẽ giải phóng khung giờ và lưu lại lịch sử.',
            readOnlyNotice: 'Quyền chỉ xem: bạn có thể xem chi tiết nhưng không thể thay đổi lịch hẹn này.',
            noHistory: 'Chưa có lịch sử thay đổi.',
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
            invalidDate: dateMessages.vi.invalidDate,
            timeRequired: 'Vui lòng nhập giờ hợp lệ (HH:MM).',
            endAfterStart: 'Giờ kết thúc phải sau giờ bắt đầu.',
            notesTooLong: 'Ghi chú không được vượt quá 2000 ký tự.',
            reasonTooLong: 'Lý do không được vượt quá 500 ký tự.',
            invalidDateRange: 'Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.',
        },
        feedback: {
            reconciled: 'Đã đối chiếu lịch hẹn. Vui lòng kiểm tra thông tin đã lưu.',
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
            'appointments.source_unavailable': 'Hãy chọn nguồn đặt lịch đang hoạt động.',
            'work.cancellation_blocked': 'Không thể hủy lịch đã gửi duyệt.',
            'work.conflict': 'Công việc đã thay đổi. Hãy tải lại để tiếp tục.',
            'work.invalid': 'Kiểm tra phương thức, số tiền và loại tiền.',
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
