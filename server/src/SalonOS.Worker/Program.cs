using Microsoft.Extensions.Hosting;

// Job handlers will dispatch Application use cases when email processing is implemented.
var builder = Host.CreateApplicationBuilder(args);
using var host = builder.Build();
await host.RunAsync();
