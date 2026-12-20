using Xunit;

namespace SalonOS.Infrastructure.Tests.Api;

public sealed class DtoNamingConventionTests
{
    [Fact]
    public void PublicHttpContractsUseDtoSuffix()
    {
        var invalidNames = typeof(Program).Assembly.GetExportedTypes()
            .Where(type => type.Namespace?.StartsWith("SalonOS.Api.Contracts", StringComparison.Ordinal) == true)
            .Where(type => !type.Name.Split('`')[0].EndsWith("Dto", StringComparison.Ordinal))
            .Select(type => type.FullName)
            .Order()
            .ToArray();

        Assert.Empty(invalidNames);
    }
}
