namespace SalonOS.Domain.Appointments;

public static class AppointmentStatus
{
    public const string PendingAssignment = "pending_assignment";
    public const string PendingConfirmation = "pending_confirmation";
    public const string Confirmed = "confirmed";
    public const string Cancelled = "cancelled";

    public static bool IsActive(string status) => status is PendingAssignment or PendingConfirmation or Confirmed;

    public static bool IsKnown(string status) => status is PendingAssignment or PendingConfirmation or Confirmed or Cancelled;

    public static bool RequiresEmployee(string status) => status is PendingConfirmation or Confirmed;
}
