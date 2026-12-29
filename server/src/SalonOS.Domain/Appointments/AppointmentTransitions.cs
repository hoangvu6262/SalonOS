namespace SalonOS.Domain.Appointments;

public static class AppointmentTransitions
{
    public static string? ForCreate(Guid? employeeId, bool confirm)
    {
        if (employeeId is null)
            return confirm ? null : AppointmentStatus.PendingAssignment;

        return confirm ? AppointmentStatus.Confirmed : AppointmentStatus.PendingConfirmation;
    }

    public static bool CanMove(string currentStatus) => AppointmentStatus.IsActive(currentStatus);

    public static string? ForAssign(string currentStatus, bool confirm)
    {
        if (!AppointmentStatus.IsActive(currentStatus))
            return null;

        if (confirm)
            return AppointmentStatus.Confirmed;

        return currentStatus == AppointmentStatus.Confirmed
            ? AppointmentStatus.Confirmed
            : AppointmentStatus.PendingConfirmation;
    }

    public static bool CanConfirm(string currentStatus) => currentStatus == AppointmentStatus.PendingConfirmation;

    public static bool CanCancel(string currentStatus) => AppointmentStatus.IsActive(currentStatus);
}
