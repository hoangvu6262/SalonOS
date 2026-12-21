using SalonOS.Application.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Gmail.ListConnections;

public sealed class ListConnectionsHandler(GmailAccess access, IGmailStore store)
{
    public async Task<OperationResult<IReadOnlyList<Inbox>>> HandleAsync(Guid account, InboxScope scope, CancellationToken ct)
    {
        if (await access.CheckAsync(account, scope, ct) is { } error)
            return OperationResult<IReadOnlyList<Inbox>>.Failure(error);
        var result = await store.ListAsync(scope, ct);
        return OperationResult<IReadOnlyList<Inbox>>.Success(result);
    }
}
