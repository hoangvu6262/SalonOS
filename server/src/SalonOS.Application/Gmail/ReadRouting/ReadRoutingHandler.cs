using SalonOS.Application.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Gmail.ReadRouting;

public sealed class ReadRoutingHandler(GmailAccess access, IGmailRoutingStore store)
{
    public async Task<OperationResult<RoutingMailbox[]>> ListAsync(Guid account, InboxScope scope, CancellationToken ct)
    {
        var allowed = await access.RoutingAsync(account, scope, ct);
        if (!allowed.IsSuccess) return OperationResult<RoutingMailbox[]>.Failure(allowed.Error!);
        return OperationResult<RoutingMailbox[]>.Success(await store.ListAsync(scope, ct));
    }

    public async Task<OperationResult<RoutingView>> HandleAsync(Guid account, InboxScope scope, Guid id, CancellationToken ct)
    {
        var allowed = await access.RoutingAsync(account, scope, ct);
        if (!allowed.IsSuccess) return OperationResult<RoutingView>.Failure(allowed.Error!);
        var view = await store.ReadAsync(allowed.Value!, id, ct);
        return view == null ? OperationResult<RoutingView>.Failure(AuthorizationErrors.ResourceNotFound)
                            : OperationResult<RoutingView>.Success(view);
    }
}
