using SalonOS.Application.Abstractions.Authentication;
using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;
using SalonOS.Application.Employees.Invitations;
using Xunit;

namespace SalonOS.Application.Tests.Employees;

public sealed class EmployeeInvitationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 4, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ReadHashesRawTokenAndUsesCurrentTime()
    {
        var store = new InvitationStore();
        var handler = new ReadInvitationHandler(store, new FixedTimeProvider(Now));

        var result = await handler.HandleAsync("raw-token", default);

        Assert.True(result.IsSuccess);
        Assert.Equal(EmployeeInvitationToken.Digest("raw-token"), store.TokenHash);
        Assert.Equal(Now, store.Now);
    }

    [Fact]
    public async Task AcceptRejectsPasswordBeforeStoreCall()
    {
        var store = new InvitationStore();
        var handler = new AcceptInvitationHandler(store, new Passwords(), new FixedTimeProvider(Now));

        var result = await handler.HandleAsync("raw-token", "short", default);

        Assert.Equal("employee_invitations.password_invalid", result.Error!.Code);
        Assert.False(store.AcceptCalled);
    }

    [Fact]
    public async Task AcceptStoresOnlyTokenAndPasswordHashes()
    {
        var store = new InvitationStore();
        var handler = new AcceptInvitationHandler(store, new Passwords(), new FixedTimeProvider(Now));

        var result = await handler.HandleAsync("raw-token", "Long-enough-password-123", default);

        Assert.True(result.IsSuccess);
        Assert.Equal(EmployeeInvitationToken.Digest("raw-token"), store.TokenHash);
        Assert.Equal("hashed-password", store.PasswordHash);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class Passwords : IPasswordService
    {
        public string Hash(string password) => "hashed-password";
        public bool Verify(string password, string? storedHash) => false;
    }

    private sealed class InvitationStore : IEmployeeInvitationStore
    {
        public string? TokenHash { get; private set; }
        public string? PasswordHash { get; private set; }
        public DateTimeOffset Now { get; private set; }
        public bool AcceptCalled { get; private set; }

        public Task<OperationResult<InvitationContext>> ReadAsync(string tokenHash, DateTimeOffset now,
            CancellationToken ct)
        {
            TokenHash = tokenHash;
            Now = now;
            return Task.FromResult(OperationResult<InvitationContext>.Success(
                new("s***@example.com", "Nguyen An", "Salon", now.AddHours(72))));
        }

        public Task<OperationResult<bool>> AcceptAsync(string tokenHash, string passwordHash,
            DateTimeOffset now, CancellationToken ct)
        {
            AcceptCalled = true;
            TokenHash = tokenHash;
            PasswordHash = passwordHash;
            Now = now;
            return Task.FromResult(OperationResult<bool>.Success(true));
        }

        public Task<OperationResult<bool>> ResendAsync(Guid organizationId, Guid employeeId, string tokenHash,
            DateTimeOffset createdAt, DateTimeOffset expiresAt, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
