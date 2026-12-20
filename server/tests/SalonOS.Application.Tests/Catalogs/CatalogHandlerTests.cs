using SalonOS.Application.Authorization;
using SalonOS.Application.Catalogs;
using SalonOS.Application.Catalogs.PaymentMethods.CreatePaymentMethod;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Application.Tests.Catalogs;

public sealed class CatalogHandlerTests
{
    [Fact]
    public async Task ReadsUseSelectedBranchButManagementAlwaysChecksOrganization()
    {
        var evaluator = new Recorder();
        var access = new CatalogAccess(evaluator);
        var branch = Guid.NewGuid();
        await access.EvaluateViewAsync(Guid.NewGuid(), Guid.NewGuid(), branch, default);
        Assert.Equal(FeatureCodes.Catalogs, evaluator.Last!.FeatureCode);
        Assert.Equal(branch, evaluator.Last.BranchId);
        Assert.Equal(PermissionCodes.CatalogsView, evaluator.Last.PermissionCode);

        var result = await new CreatePaymentMethodHandler(access, null!)
            .HandleAsync(Guid.NewGuid(), Guid.NewGuid(), new("", "", -1), default);
        Assert.Equal(AuthorizationErrors.PermissionDenied, result.Error);
        Assert.Null(evaluator.Last.BranchId);
        Assert.Equal(PermissionCodes.CatalogsManage, evaluator.Last.PermissionCode);
    }

    private sealed class Recorder : IAccessEvaluator
    {
        public AccessRequest? Last { get; private set; }

        public Task<OperationResult<AccessSnapshot>> EvaluateAsync(AccessRequest request, CancellationToken ct)
        {
            Last = request;
            return Task.FromResult(OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.PermissionDenied));
        }
    }
}
