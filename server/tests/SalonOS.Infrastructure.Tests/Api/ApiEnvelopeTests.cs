using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Api;

public sealed class ApiEnvelopeTests
{
    [Fact]
    public async Task BusinessErrorsUseEnvelopeWhileHealthKeepsProbeContract()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:SalonOS", "Host=localhost;Database=unused;Username=unused;Password=unused"));
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        var unauthorized = await client.GetAsync("/api/auth/session");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        var error = await unauthorized.Content.ReadFromJsonAsync<ApiErrorProbe>();
        Assert.False(error!.Success);
        Assert.Equal("authentication.required", error.Error.Code);
        Assert.False(string.IsNullOrWhiteSpace(error.Error.TraceId));

        var health = await client.GetFromJsonAsync<JsonElement>("/health/live");
        Assert.False(health.TryGetProperty("success", out _));
    }

    private sealed record ApiErrorProbe(bool Success, ErrorProbe Error);
    private sealed record ErrorProbe(string Code, string TraceId);
}
