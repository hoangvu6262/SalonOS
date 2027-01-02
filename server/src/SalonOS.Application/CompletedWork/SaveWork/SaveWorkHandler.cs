using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Abstractions.CompletedWork;
using SalonOS.Application.Appointments;
using SalonOS.Application.Common;
using SalonOS.Domain.Appointments;
using SalonOS.Domain.CompletedWork;

namespace SalonOS.Application.CompletedWork.SaveWork;

public sealed class SaveWorkHandler(WorkAccess access, IAppointmentStore appointments, IWorkStore store)
{
    public async Task<OperationResult<WorkReceipt>> HandleAsync(
        Guid accountId, WorkKey key, WorkInput input, bool correction, CancellationToken ct)
    {
        var initial = await access.CheckAsync(accountId, key, correction, ct);
        if (!initial.IsSuccess) return Fail(initial.Error!);
        var normalized = Normalize(input);
        if (!normalized.IsSuccess) return Fail(normalized.Error!);
        input = normalized.Value!;

        return await appointments.ExecuteBranchLockedAsync(key.OrganizationId, key.BranchId, async tx =>
        {
            var visit = await tx.GetForUpdateAsync(key.OrganizationId, key.BranchId, key.AppointmentId, ct);
            if (visit is null) return Fail(AppointmentErrors.NotFound);
            var check = await access.CheckAsync(accountId, key, correction, ct);
            if (!check.IsSuccess) return Fail(check.Error!);
            var grant = check.Value!;
            if (!grant.CanManage && !await store.IsAssignedAsync(key, grant.MemberId, ct))
                return Fail(AppointmentErrors.NotFound);

            var identity = JsonSerializer.Serialize(new { key, grant.MemberId, correction, input });
            var replay = await store.FindRequestAsync(key, input.RequestId, ct);
            if (replay is not null)
                return replay.Identity == identity
                    ? OperationResult<WorkReceipt>.Success(new(replay.Revision)) : Fail(WorkErrors.Conflict);

            if (visit.Status != AppointmentStatus.Confirmed || visit.EmployeeId is null)
                return Fail(AppointmentErrors.InvalidStatus);
            if (visit.Version != input.ExpectedVersion) return Fail(AppointmentErrors.StaleVersion);
            if (correction != visit.WorkRevision.HasValue || input.ExpectedRevision != visit.WorkRevision)
                return Fail(WorkErrors.Conflict);
            return await store.AppendAsync(key, grant.MemberId, input, new(input.RequestId, identity), ct);
        }, ct);
    }

    private static OperationResult<WorkReceipt> Fail(ApplicationError error) => OperationResult<WorkReceipt>.Failure(error);

    private static bool Parse(string? value, out decimal amount)
    {
        amount = 0;
        return value is not null && Regex.IsMatch(value, WorkAmounts.Pattern)
            && decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
    }

    private static OperationResult<WorkInput> Normalize(WorkInput input)
    {
        static OperationResult<WorkInput> Invalid(string field, string message) =>
            OperationResult<WorkInput>.Failure(WorkErrors.Invalid(field, message));

        if (input.RequestId == Guid.Empty || input.ExpectedVersion <= 0 || input.ExpectedRevision is <= 0)
            return Invalid("requestId", "A request ID and positive versions are required.");
        if (input.BookingSourceId == Guid.Empty) return OperationResult<WorkInput>.Failure(AppointmentErrors.SourceUnavailable);
        var currency = input.Currency?.Trim().ToUpperInvariant();
        if (currency is null || !Regex.IsMatch(currency, @"\A[A-Z]{3}\z"))
            return OperationResult<WorkInput>.Failure(WorkErrors.Currency);
        if (!Parse(input.Points, out var points)) return Invalid("points", "Invalid points.");
        if (!Parse(input.Discount, out var discount)) return Invalid("discount", "Invalid discount.");
        if (input.Payments is null) return Invalid("payments", "Supply payment lines or an empty array.");
        var amounts = new List<decimal>();
        var lines = new List<WorkLineInput>();
        foreach (var line in input.Payments)
        {
            if (line is null || line.MethodId == Guid.Empty || !Parse(line.Amount, out var amount) || amount <= 0)
                return Invalid($"payments.{lines.Count}", "Choose a method and enter a positive amount.");
            amounts.Add(amount);
            lines.Add(line with { Amount = WorkAmounts.Format(amount) });
        }
        if (WorkAmounts.Calculate(amounts, points, discount) is null)
            return Invalid("points", "Enter a payment or positive points.");
        return OperationResult<WorkInput>.Success(input with
        {
            Currency = currency, Points = WorkAmounts.Format(points), Discount = WorkAmounts.Format(discount),
            Payments = lines, Notes = input.Notes?.Trim()
        });
    }
}
