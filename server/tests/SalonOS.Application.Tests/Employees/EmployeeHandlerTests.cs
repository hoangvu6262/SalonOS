using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Application.Employees;
using SalonOS.Application.Employees.CreateEmployee;
using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Application.Tests.Employees;

public sealed class EmployeeHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 3, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateEmployeeNormalizesEmailAndCreatesExpiringInvitation()
    {
        var organizationId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var store = new RecordingEmployeeStore();
        var handler = new CreateEmployeeHandler(
            new EmployeeAccess(new StubAccessEvaluator(AuthorizedSnapshot(accountId, organizationId))),
            store,
            new FixedTimeProvider(Now));

        var result = await handler.HandleAsync(accountId, organizationId, new(
            "  STAFF@SALONOS.LOCAL ", "  Nguyen An  ", "  +84901234567  ", new(2027, 1, 1),
            [new(branchId, new(2027, 1, 1))],
            new(Guid.NewGuid(), Guid.NewGuid(), new(2027, 1, 1), 150_000m)), default);

        Assert.True(result.IsSuccess);
        Assert.NotEmpty(result.Value!.InvitationToken);
        Assert.Equal("staff@salonos.local", store.Data!.Email);
        Assert.Equal("Nguyen An", store.Data.FullName);
        Assert.Equal(Now.AddHours(72), store.Data.InvitationExpiresAt);
        Assert.NotEqual(result.Value.InvitationToken, store.Data.InvitationTokenHash);
    }

    [Fact]
    public async Task CreateEmployeeRequiresBranch()
    {
        var organizationId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var store = new RecordingEmployeeStore();
        var handler = new CreateEmployeeHandler(
            new EmployeeAccess(new StubAccessEvaluator(AuthorizedSnapshot(accountId, organizationId))),
            store,
            new FixedTimeProvider(Now));

        var result = await handler.HandleAsync(accountId, organizationId, new(
            "staff@salonos.local", "Nguyen An", "+84901234567", new(2027, 1, 1), [],
            new(Guid.NewGuid(), Guid.NewGuid(), new(2027, 1, 1), 0m)), default);

        Assert.Equal("employees.invalid", result.Error!.Code);
        Assert.Contains("branches", result.Error.FieldErrors!);
        Assert.Null(store.Data);
    }

    [Fact]
    public async Task CompensationRequiresPayrollFeature()
    {
        var organizationId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var snapshot = AuthorizedSnapshot(accountId, organizationId) with
        {
            EnabledFeatures = new HashSet<string>(StringComparer.Ordinal) { FeatureCodes.Employees }
        };
        var access = new EmployeeAccess(new StubAccessEvaluator(snapshot));

        var result = await access.EditCompensationAsync(accountId, organizationId, default);

        Assert.Equal("authorization.feature_disabled", result.Error!.Code);
    }

    private static AccessSnapshot AuthorizedSnapshot(Guid accountId, Guid organizationId) => new(
        accountId, organizationId, Guid.NewGuid(), null,
        new HashSet<string>(StringComparer.Ordinal) { FeatureCodes.Employees, FeatureCodes.Payroll },
        new HashSet<string>(StringComparer.Ordinal)
        {
            PermissionCodes.EmployeesAdd,
            PermissionCodes.EmployeesEditCompensation
        }, []);

    private sealed class StubAccessEvaluator(AccessSnapshot snapshot) : IAccessEvaluator
    {
        public Task<OperationResult<AccessSnapshot>> EvaluateAsync(
            AccessRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(snapshot.Permissions.Contains(request.PermissionCode)
                ? OperationResult<AccessSnapshot>.Success(snapshot)
                : OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.PermissionDenied));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class RecordingEmployeeStore : IEmployeeStore
    {
        public CreateEmployeeData? Data { get; private set; }

        public Task<OperationResult<EmployeeDirectoryItem>> CreateAsync(
            Guid organizationId, CreateEmployeeData data, CancellationToken ct)
        {
            Data = data;
            var employee = new EmployeeDirectoryItem(Guid.NewGuid(), "EMP-000001", data.FullName,
                data.Email, data.Phone, data.StartDate, null, 1, []);
            return Task.FromResult(OperationResult<EmployeeDirectoryItem>.Success(employee));
        }

        public Task<IReadOnlyList<EmployeeDirectoryItem>> ListAsync(Guid organizationId, Guid? branchId,
            DateOnly effectiveOn, string search, bool? active, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<OperationResult<EmployeeDirectoryItem>> GetAsync(
            Guid organizationId, Guid employeeId, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<OperationResult<EmployeeDirectoryItem>> UpdateAsync(Guid organizationId, Guid employeeId,
            UpdateEmployeeCommand command, CancellationToken ct) => throw new NotSupportedException();

        public Task<OperationResult<EmployeeDirectoryItem>> ChangeBranchesAsync(Guid organizationId,
            Guid employeeId, ChangeEmployeeBranchesCommand command, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<EmployeeCompensationView>> ListCompensationAsync(Guid organizationId,
            Guid employeeId, CancellationToken ct) => throw new NotSupportedException();

        public Task<OperationResult<EmployeeCompensationView>> ChangeCompensationAsync(Guid organizationId,
            Guid employeeId, ChangeEmployeeCompensationCommand command, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<OperationResult<EmployeeDirectoryItem>> TerminateAsync(Guid organizationId, Guid employeeId,
            TerminateEmployeeCommand command, DateTimeOffset now, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
