using SalonOS.Application.Authorization;

namespace SalonOS.Application.Abstractions.Authorization;

public interface IAccessSnapshotReader
{
    Task<AccessSnapshot?> ReadAsync(
        Guid accountId,
        Guid organizationId,
        Guid? branchId,
        CancellationToken cancellationToken);
}
