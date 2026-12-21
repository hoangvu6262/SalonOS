using SalonOS.Application.Common;
using SalonOS.Domain.Gmail;
namespace SalonOS.Application.Gmail.ChangeConnection;

public sealed class ChangeConnectionHandler(GmailAccess access, IGmailStore store, IGoogleAuthorization google)
{
    public async Task<OperationResult<bool>> HandleAsync(Guid account, InboxScope scope, Guid id, long version,
        ConnectionAction action, CancellationToken ct)
    {
        if (await access.CheckAsync(account, scope, ct) is { } error) return OperationResult<bool>.Failure(error);
        var result = await store.ChangeAsync(scope, id, version, action, ct);
        if (!result.Applied) return OperationResult<bool>.Failure(GmailErrors.Conflict);
        var confirmed = action != ConnectionAction.Disconnect || (result.RefreshToken is { } token &&
            await google.RevokeAsync(token, CancellationToken.None));
        return OperationResult<bool>.Success(confirmed);
    }
}
