using System.Text;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Application.Authentication.SetPassword;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Domain.Authentication;
using SalonOS.Infrastructure;

const string connectionVariable = "SALONOS_PROVISION_CONNECTION";
const int invalidInput = 2;
const int failure = 1;

const string setPassword = "--set-password";
if (args is not [setPassword, _] and not [_, _, _, _, _])
{
    Console.Error.WriteLine("Usage: SalonOS.ProvisionOrganization <organization-uuid> <name> <branch> <time-zone> <admin-email>");
    Console.Error.WriteLine($"   or: SalonOS.ProvisionOrganization {setPassword} <account-uuid>");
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
    services.AddScoped<SetPasswordHandler>();
    await using var provider = services.BuildServiceProvider();
    await using var scope = provider.CreateAsyncScope();
    if (args is [setPassword, var account])
    {
        if (!Guid.TryParse(account, out var accountId))
            throw new ArgumentException("Use the account UUID.", nameof(account));

        var password = ReadPassword();
        if (!PasswordPolicy.IsValid(password))
        {
            Console.Error.WriteLine($"Use {PasswordPolicy.MinimumLength} to {PasswordPolicy.MaximumLength} characters.");
            return invalidInput;
        }
        var passwords = scope.ServiceProvider.GetRequiredService<SetPasswordHandler>();
        await passwords.HandleAsync(accountId, password, CancellationToken.None);
        Console.WriteLine($"Password set for account {accountId}. Previous sessions revoked.");
        return 0;
    }

    if (args is not [var id, var name, var branch, var timeZone, var email] || !Guid.TryParse(id, out var organizationId))
        throw new ArgumentException("Use an organization UUID.", "organizationId");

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

static string ReadPassword()
{
    if (Console.IsInputRedirected)
        return Console.ReadLine() ?? string.Empty;

    Console.Error.Write("New password (hidden): ");
    var buffer = new StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter)
        {
            Console.Error.WriteLine();
            return buffer.ToString();
        }
        if (key.Key == ConsoleKey.Backspace && buffer.Length > 0)
            buffer.Length--;
        else if (!char.IsControl(key.KeyChar))
            buffer.Append(key.KeyChar);
    }
}
