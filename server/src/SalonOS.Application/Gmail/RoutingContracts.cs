using SalonOS.Application.Common;
using SalonOS.Domain.Gmail;

namespace SalonOS.Application.Gmail;

public sealed record RoutingMailbox(Guid Id, Guid? BranchId, string Email, bool Configured);
public sealed record RoutingOption(Guid Id, string Name);
public sealed record ProviderOption(string Code, string Name, bool Available, bool ProductionVerified);
public sealed record StaffRule(Guid EmployeeId, string Alias);
public sealed record ServiceRule(Guid BranchId, string Label, Guid[] ServiceIds);
public sealed record SourceRule(string Provider, Guid CustomerSourceId, bool Enabled,
    BranchRule[] Branches, StaffRule[] Staff, ServiceRule[]? Services = null);
public sealed record RoutingEdit(long Version, SourceRule[] Sources);
public sealed record RoutingView(RoutingEdit Edit, ProviderOption[] Providers,
    RoutingOption[] CustomerSources, RoutingOption[] Branches, RoutingOption[] Employees,
    bool CanSelectSources, bool CanSelectEmployees,
    IReadOnlyDictionary<Guid, RoutingOption[]>? ServiceOptions = null, bool CanSelectServices = false);
public interface IGmailRoutingStore
{
    Task<RoutingMailbox[]> ListAsync(InboxScope scope, CancellationToken ct);
    Task<RoutingView?> ReadAsync(GmailLookupScope scope, Guid id, CancellationToken ct);
    Task<OperationResult<long>> ReplaceAsync(GmailLookupScope scope, Guid id, RoutingEdit edit, CancellationToken ct);
}
