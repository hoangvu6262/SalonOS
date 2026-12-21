using SalonOS.Application.Authentication;
using SalonOS.Application.Common;

namespace SalonOS.Application.Gmail.Authorize;

public sealed class AuthorizeHandler(GmailAccess access, IGmailStore store, IGoogleAuthorization google, TimeProvider clock)
{
    public async Task<OperationResult<string>> HandleAsync(Guid account, string session, InboxScope scope,
        Guid? id, long version, DateOnly? start, CancellationToken ct)
    {
        if (await access.CheckAsync(account, scope, ct) is { } error) return OperationResult<string>.Failure(error);
        if (id is null && (start is null || start == DateOnly.MinValue))
            return OperationResult<string>.Failure(GmailErrors.Invalid);
        if (!google.Configured) return OperationResult<string>.Failure(GmailErrors.Configuration);
        var state = new Challenge(account, SessionToken.Hash(session), scope, id ?? Guid.NewGuid(), version,
            Guid.NewGuid(), clock.GetUtcNow() + SyncSettings.ConsentLifetime, SessionToken.Generate());
        return await store.BeginAsync(state, start, ct)
            ? OperationResult<string>.Success(google.Url(state))
            : OperationResult<string>.Failure(GmailErrors.Conflict);
    }
}
