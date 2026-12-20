using Microsoft.Extensions.DependencyInjection;
using SalonOS.Application.PayrollCodes.CreatePayrollCode;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Api;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void ApplicationServicesHaveOneCompositionRootRegistration()
    {
        var extensionType = typeof(Program).Assembly.GetType("SalonOS.Api.ApplicationDependencyInjection");
        Assert.NotNull(extensionType);
        var addApplication = extensionType.GetMethod("AddApplication");
        Assert.NotNull(addApplication);

        var services = new ServiceCollection();
        addApplication.Invoke(null, [services]);

        Assert.Contains(services, descriptor =>
            descriptor.ServiceType == typeof(CreatePayrollCodeHandler) &&
            descriptor.Lifetime == ServiceLifetime.Scoped);
    }
}
