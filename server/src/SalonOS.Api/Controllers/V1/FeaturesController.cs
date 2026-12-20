using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Authorization;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.Features.ListFeatures;
using SalonOS.Application.Features.SetFeatureState;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/features")]
public sealed class FeaturesController(
    ListFeaturesHandler listFeatures,
    SetFeatureStateHandler setFeatureState) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<FeatureResponseDto>>>> List(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var result = await listFeatures.HandleAsync(AccountId(), organizationId, cancellationToken);
        return this.ToActionResult(result.Map<IReadOnlyList<FeatureResponseDto>>(features =>
            features.Select(FeatureResponseDto.From).ToArray()));
    }

    [HttpPut("{featureCode}")]
    public async Task<ActionResult<ApiResponseDto<FeatureResponseDto>>> Set(
        Guid organizationId,
        string featureCode,
        SetFeatureStateRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await setFeatureState.HandleAsync(new(
            AccountId(), organizationId, featureCode, request.IsEnabled,
            request.ExpectedVersion, HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(FeatureResponseDto.From));
    }

    private Guid AccountId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
