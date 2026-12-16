using SalonOS.Application.Abstractions.Health;

namespace SalonOS.Application.SystemHealth.GetReadiness;

public sealed class GetReadinessHandler(IDatabaseReadiness database)
{
    public Task<bool> HandleAsync(CancellationToken cancellationToken) =>
        database.CanConnectAsync(cancellationToken);
}
