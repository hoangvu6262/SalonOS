using SalonOS.Application.Abstractions.Authentication;
using SalonOS.Domain.Authentication;

namespace SalonOS.Application.Authentication.SetPassword;

public sealed class SetPasswordHandler(ICredentialStore credentials, IPasswordService passwords)
{
    public Task HandleAsync(Guid accountId, string password, CancellationToken cancellationToken)
    {
        if (accountId == Guid.Empty)
            throw new ArgumentException("An account ID is required.", nameof(accountId));

        if (!PasswordPolicy.IsValid(password))
            throw new ArgumentException(
                $"Use {PasswordPolicy.MinimumLength} to {PasswordPolicy.MaximumLength} characters.", nameof(password));

        return credentials.ReplaceAsync(accountId, passwords.Hash(password), cancellationToken);
    }
}
