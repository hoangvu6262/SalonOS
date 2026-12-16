using Microsoft.Extensions.DependencyInjection;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Infrastructure;

const string connectionVariable = "SALONOS_PROVISION_CONNECTION";
const int invalidInput = 2;
const int failure = 1;

if (args is not [var id, var name, var branch, var timeZone, var email] || !Guid.TryParse(id, out var organizationId))
{
    Console.Error.WriteLine("Usage: SalonOS.ProvisionOrganization <organization-uuid> <name> <branch> <time-zone> <admin-email>");
    return invalidInput;
}

var connection = Environment.GetEnvironmentVariable(connectionVariable);
if (string.IsNullOrWhiteSpace(connection))
{
    Console.Error.WriteLine($"Configure {connectionVariable} for the target database.");
    return invalidInput;
}

try
{
    var services = new ServiceCollection();
    services.AddInfrastructure(connection);
    services.AddScoped<ProvisionOrganizationHandler>();
    await using var provider = services.BuildServiceProvider();
    await using var scope = provider.CreateAsyncScope();
    var handler = scope.ServiceProvider.GetRequiredService<ProvisionOrganizationHandler>();
    var result = await handler.HandleAsync(new(organizationId, name, branch, timeZone, email), CancellationToken.None);
    Console.WriteLine($"Organization: {result.OrganizationId}  Branch: {result.BranchId}");
    Console.WriteLine($"Administrator account: {result.AccountId}  Member: {result.MemberId}");
    return 0;
}
catch (OrganizationAlreadyExistsException error)
{
    Console.Error.WriteLine(error.Message);
    return failure;
}
catch (ArgumentException error)
{
    Console.Error.WriteLine(error.ParamName is null
        ? "Invalid provisioning arguments or connection settings."
        : $"Invalid input for {error.ParamName}.");
    return invalidInput;
}
catch (Exception error)
{
    Console.Error.WriteLine($"Provisioning failed ({error.GetType().Name}). Check the target database and migrations.");
    return failure;
}
