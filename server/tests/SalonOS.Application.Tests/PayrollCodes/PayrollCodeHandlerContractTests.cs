using SalonOS.Application.PayrollCodes.CreatePayrollCode;
using Xunit;

namespace SalonOS.Application.Tests.PayrollCodes;

public sealed class PayrollCodeHandlerContractTests
{
    [Fact]
    public void CreateUseCaseAcceptsOneCommandDto()
    {
        var handle = typeof(CreatePayrollCodeHandler).GetMethods()
            .Single(method => method.Name == "HandleAsync");
        var parameters = handle.GetParameters();

        Assert.Equal(4, parameters.Length);
        Assert.Equal("CreatePayrollCodeCommand", parameters[2].ParameterType.Name);
    }
}
