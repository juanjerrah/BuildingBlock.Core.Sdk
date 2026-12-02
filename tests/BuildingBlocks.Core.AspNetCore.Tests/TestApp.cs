using System.Text.Json;
using BuildingBlocks.Core.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Core.AspNetCore.Tests;

/// <summary>API em memória (TestServer) com o tratamento de erros configurado como num serviço real.</summary>
internal sealed class TestApp : IAsyncDisposable
{
    private readonly WebApplication _app;

    private TestApp(WebApplication app)
    {
        _app = app;
        Client = app.GetTestClient();
    }

    public HttpClient Client { get; }

    public static async Task<TestApp> StartAsync(
        Action<WebApplication>? map = null,
        Action<ApiErrorHandlingOptions>? configure = null,
        string environment = "Production",
        Action<IServiceCollection>? servicesBefore = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        servicesBefore?.Invoke(builder.Services);
        builder.Services.AddControllers().AddApplicationPart(typeof(TestApp).Assembly);
        builder.Services.AddApiErrorHandling(configure);

        var app = builder.Build();
        app.UseApiErrorHandling();
        app.MapControllers();
        map?.Invoke(app);

        await app.StartAsync(TestContext.Current.CancellationToken);
        return new TestApp(app);
    }

    public async Task<(int Status, JsonElement Body)> GetAsync(string path) =>
        await ReadAsync(await Client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken));

    public async Task<(int Status, JsonElement Body)> PostJsonAsync(string path, string json)
    {
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        return await ReadAsync(await Client.PostAsync(new Uri(path, UriKind.Relative), content, TestContext.Current.CancellationToken));
    }

    public static async Task<(int Status, JsonElement Body)> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.StartsWith("application/json", response.Content.Headers.ContentType?.MediaType ?? string.Empty);
            return ((int)response.StatusCode, JsonDocument.Parse(text).RootElement.Clone());
        }
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }
}

internal static class JsonAssertions
{
    public static string? Str(this JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) ? value.GetString() : null;

    public static JsonElement[] ErrorsOf(this JsonElement body) => [.. body.GetProperty("errors").EnumerateArray()];

    public static void AssertFailure(this JsonElement body, string message)
    {
        Assert.False(body.GetProperty("success").GetBoolean());
        Assert.Equal(message, body.Str("message"));
        Assert.False(string.IsNullOrEmpty(body.Str("traceId")));
    }
}
