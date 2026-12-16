using SalonOS.Application.Abstractions.Health;
using SalonOS.Application.SystemHealth.GetReadiness;
using Xunit;

namespace SalonOS.Application.Tests;

public sealed class GetReadinessHandlerTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReturnsActualDependencyStateAndForwardsCancellation(bool available)
    {
        using var cancellation = new CancellationTokenSource();
        var database = new DatabaseProbe(available);
        var handler = new GetReadinessHandler(database);

        Assert.Equal(available, await handler.HandleAsync(cancellation.Token));
        Assert.Equal(cancellation.Token, database.ReceivedToken);
    }

    [Fact]
    public void CoreAssembliesDoNotReferenceInfrastructureOrWebFrameworks()
    {
        var assemblies = new[] { typeof(GetReadinessHandler).Assembly, typeof(Domain.AssemblyReference).Assembly };
        foreach (var reference in assemblies.SelectMany(assembly => assembly.GetReferencedAssemblies()))
        {
            Assert.DoesNotContain("Infrastructure", reference.Name!);
            Assert.DoesNotContain("EntityFrameworkCore", reference.Name!);
            Assert.DoesNotContain("AspNetCore", reference.Name!);
            Assert.DoesNotContain("Npgsql", reference.Name!);
        }
    }

    private sealed class DatabaseProbe(bool available) : IDatabaseReadiness
    {
        public CancellationToken ReceivedToken { get; private set; }
        public Task<bool> CanConnectAsync(CancellationToken cancellationToken)
        {
            ReceivedToken = cancellationToken;
            return Task.FromResult(available);
        }
    }
}
