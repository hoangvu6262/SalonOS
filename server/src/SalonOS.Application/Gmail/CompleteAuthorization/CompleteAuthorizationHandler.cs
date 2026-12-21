using SalonOS.Application.Authentication;
using SalonOS.Application.Common;

namespace SalonOS.Application.Gmail.CompleteAuthorization;

public sealed class CompleteAuthorizationHandler(GmailAccess access, IGmailStore store,
    IGoogleAuthorization google, TimeProvider clock)
{
    public async Task<OperationResult<Guid>> HandleAsync(Guid account, string session, string state, string? code, CancellationToken ct)
    {
        var request = google.Read(state);
        if (request is null || request.ExpiresAt <= clock.GetUtcNow() || request.AccountId != account ||
            request.SessionHash != SessionToken.Hash(session))
            return OperationResult<Guid>.Failure(GmailErrors.Consent);
        if (await access.CheckAsync(account, request.Scope, ct) is { } error) return OperationResult<Guid>.Failure(error);
        if (!await store.ConsumeAsync(request, ct) || string.IsNullOrWhiteSpace(code))
            return OperationResult<Guid>.Failure(GmailErrors.Consent);
        try
        {
            var grant = await google.ExchangeAsync(code, request.Verifier, ct);
            if (await access.CheckAsync(account, request.Scope, ct) is { } revoked) return OperationResult<Guid>.Failure(revoked);
            return await store.ConnectAsync(request, grant, ct) ? OperationResult<Guid>.Success(request.Id)
                : OperationResult<Guid>.Failure(GmailErrors.Conflict);
        }
        catch (GoogleFailure) { return OperationResult<Guid>.Failure(GmailErrors.Remote); }
    }
}
