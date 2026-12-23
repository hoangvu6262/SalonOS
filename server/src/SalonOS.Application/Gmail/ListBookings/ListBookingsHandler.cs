using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Gmail;

namespace SalonOS.Application.Gmail.ListBookings;

public sealed record BookingMailbox(Guid Id, Guid? BranchId, string Email);
public sealed record BookingRow(string Id, string Status, DateTimeOffset ProcessedAt, string? Reference,
    string? Provider, string? CustomerSource, string? StoreId, string? SalonName, string? Address,
    string? Branch, string? RequestedEmployee, bool NoPreference, string? Employee, DateTime? LocalStart,
    int? DurationMinutes, string? Service, long? Quoted, long? Points, long? Expected, string? Reason);
public sealed record BookingPage(BookingRow[] Items, bool HasMore);

public interface IBookingReader
{
    Task<BookingMailbox[]> MailboxesAsync(InboxScope scope, CancellationToken ct);
    Task<BookingPage?> ReadAsync(GmailLookupScope scope, Guid id, string search, MessageState? status,
        int offset, int limit, CancellationToken ct);
}

public sealed class ListBookingsHandler(GmailAccess access, IBookingReader reader)
{
    private const int PageSize = 20;
    private static readonly ApplicationError InvalidFilter =
        new("gmail.invalid_booking_filter", "Check booking filters.", ErrorKind.Validation);

    public async Task<OperationResult<BookingMailbox[]>> MailboxesAsync(Guid account, InboxScope scope, CancellationToken ct)
    {
        var allowed = await access.BookingsAsync(account, scope, ct);
        if (!allowed.IsSuccess) return OperationResult<BookingMailbox[]>.Failure(allowed.Error!);
        return OperationResult<BookingMailbox[]>.Success(await reader.MailboxesAsync(scope, ct));
    }

    public async Task<OperationResult<BookingPage>> HandleAsync(Guid account, InboxScope scope, Guid id,
        string? search, string? status, int page, CancellationToken ct)
    {
        var allowed = await access.BookingsAsync(account, scope, ct);
        if (!allowed.IsSuccess) return OperationResult<BookingPage>.Failure(allowed.Error!);
        MessageState? filter = status switch
        {
            nameof(MessageState.Parsed) => MessageState.Parsed,
            nameof(MessageState.NeedsReview) => MessageState.NeedsReview,
            _ => null
        };
        if (page < 1 || page > int.MaxValue / PageSize || (!string.IsNullOrEmpty(status) && filter == null))
            return OperationResult<BookingPage>.Failure(InvalidFilter);
        var result = await reader.ReadAsync(allowed.Value!, id, search?.Trim() ?? "", filter,
            (page - 1) * PageSize, PageSize, ct);
        return result == null ? OperationResult<BookingPage>.Failure(AuthorizationErrors.ResourceNotFound)
                              : OperationResult<BookingPage>.Success(result);
    }
}
