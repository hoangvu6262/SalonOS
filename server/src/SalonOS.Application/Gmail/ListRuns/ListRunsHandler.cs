using SalonOS.Application.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Gmail.ListRuns;

public sealed class ListRunsHandler(GmailAccess access, IGmailStore store)
{
    public async Task<OperationResult<IReadOnlyList<RunSummary>>> HandleAsync(Guid account, InboxScope scope, Guid id, CancellationToken ct)
    {
        if (await access.CheckAsync(account, scope, ct) is { } error)
            return OperationResult<IReadOnlyList<RunSummary>>.Failure(error);
        var result = await store.HistoryAsync(scope, id, ct);
        return result is { } value ? OperationResult<IReadOnlyList<RunSummary>>.Success(value)
            : OperationResult<IReadOnlyList<RunSummary>>.Failure(AuthorizationErrors.ResourceNotFound);
    }
}
