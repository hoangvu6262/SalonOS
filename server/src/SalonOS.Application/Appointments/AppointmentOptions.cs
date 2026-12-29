namespace SalonOS.Application.Appointments;

public sealed record AppointmentOptions(
    int MaxUnassignedCluster = 20,
    int MaxNotesLength = 2000,
    int MaxReasonLength = 500);
