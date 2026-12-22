using SalonOS.Application.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Gmail.QueueSync;

public sealed class QueueSyncHandler(GmailAccess access, IGmailStore store)
{
    public async Task<OperationResult<Guid>> HandleAsync(Guid account, InboxScope scope, Guid id, long version, CancellationToken ct)
    {
        if (await access.CheckAsync(account, scope, ct) is { } error)
            return OperationResult<Guid>.Failure(error);
        var result = await store.QueueAsync(scope, id, version, ct);
        return result is { } value ? OperationResult<Guid>.Success(value)
            : OperationResult<Guid>.Failure(GmailErrors.Conflict);
    }
}
