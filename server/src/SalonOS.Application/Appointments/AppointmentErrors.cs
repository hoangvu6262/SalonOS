using SalonOS.Application.Common;

namespace SalonOS.Application.Appointments;

public static class AppointmentErrors
{
    public static readonly ApplicationError SourceUnavailable = new(
        "appointments.source_unavailable", "Choose an active booking source.", ErrorKind.Validation);

    public static readonly ApplicationError SlotUnavailable = new(
        "appointments.slot_unavailable",
        "The selected employee already has an overlapping appointment.",
        ErrorKind.Conflict);

    public static readonly ApplicationError NoPlaceAvailable = new(
        "appointments.no_place_available",
        "No eligible place remains for this time interval.",
        ErrorKind.Conflict);

    public static readonly ApplicationError EmployeeUnavailable = new(
        "appointments.employee_unavailable",
        "The selected employee is not eligible for this appointment.",
        ErrorKind.Validation);

    public static readonly ApplicationError InvalidEnd = new(
        "appointments.invalid_end",
        "The end time must be a valid whole-minute branch time after the start time.",
        ErrorKind.Validation);

    public static readonly ApplicationError InvalidStatus = new(
        "appointments.invalid_status",
        "This action is not allowed for the appointment's current status.",
        ErrorKind.Conflict);

    public static readonly ApplicationError StaleVersion = new(
        "appointments.stale_version",
        "The appointment was modified by another request. Reload and try again.",
        ErrorKind.Conflict);

    public static readonly ApplicationError CustomerConflict = new(
        "appointments.customer_conflict",
        "The supplied phone and email match different customer profiles.",
        ErrorKind.Conflict);

    public static readonly ApplicationError CapacityCheckTooLarge = new(
        "appointments.capacity_check_too_large",
        "Too many overlapping unassigned holds to evaluate safely.",
        ErrorKind.Unavailable);

    public static readonly ApplicationError NotFound = new(
        "appointments.not_found",
        "The appointment was not found.",
        ErrorKind.NotFound);

    public static readonly ApplicationError InvalidDateRange = new(
        "appointments.invalid_date_range",
        "The start date must be on or before the end date.",
        ErrorKind.Validation);

    public static readonly ApplicationError DateRangeTooLarge = new(
        "appointments.date_range_too_large",
        "The selected date range exceeds the maximum allowed window.",
        ErrorKind.Validation);

    public static ApplicationError Validation(string field, string message) => new(
        "validation.invalid_request",
        message,
        ErrorKind.Validation,
        new Dictionary<string, string[]>(StringComparer.Ordinal) { [field] = [message] });
}
