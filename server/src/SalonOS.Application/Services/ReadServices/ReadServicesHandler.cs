using SalonOS.Domain.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Services.ReadServices;

public sealed class ReadServicesHandler(ServiceAccess access, IServiceStore store)
{
    public async Task<OperationResult<ServiceList>> HandleAsync(Guid account, Guid org, Guid? branch, CancellationToken ct)
    {
        var grant = await access.CheckAsync(account, org, branch, PermissionCodes.ServicesView, ct);
        if (!grant.IsSuccess) return OperationResult<ServiceList>.Failure(grant.Error!);
        return OperationResult<ServiceList>.Success(await store.ReadAsync(org, branch,
            branch.HasValue && ServiceAccess.Directory(grant.Value!), ct));
    }
}
