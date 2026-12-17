using SalonOS.Application.Common;

namespace SalonOS.Application.Authorization;

public interface IAccessEvaluator
{
    Task<OperationResult<AccessSnapshot>> EvaluateAsync(
        AccessRequest request,
        CancellationToken cancellationToken);
}
