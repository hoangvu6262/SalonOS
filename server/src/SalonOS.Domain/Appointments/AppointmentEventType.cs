namespace SalonOS.Domain.Appointments;

public static class AppointmentEventType
{
    public const string Created = "created";
    public const string Rescheduled = "rescheduled";
    public const string Assigned = "assigned";
    public const string Confirmed = "confirmed";
    public const string Cancelled = "cancelled";
}
