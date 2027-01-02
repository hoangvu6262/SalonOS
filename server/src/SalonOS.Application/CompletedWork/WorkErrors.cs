using SalonOS.Application.Common;

namespace SalonOS.Application.CompletedWork;

public static class WorkErrors
{
    public static readonly ApplicationError Conflict = new("work.conflict",
        "The submitted work has changed. Reload before saving.", ErrorKind.Conflict);
    public static readonly ApplicationError Cancellation = new("work.cancellation_blocked",
        "Submitted work prevents cancellation.", ErrorKind.Conflict);
    public static readonly ApplicationError Method = Invalid("payments", "Select an active payment method.");
    public static readonly ApplicationError Currency = Invalid("currency", "Specify a valid currency and keep it unchanged.");

    public static ApplicationError Invalid(string field, string message) =>
        new("work.invalid", message, ErrorKind.Validation, new Dictionary<string, string[]> { [field] = [message] });
}
