// Namespace do pipeline para que a extensão apareça sem "using" extra no Program.cs.
#pragma warning disable IDE0130
namespace Microsoft.AspNetCore.Builder;
#pragma warning restore IDE0130

/// <summary>Middleware do tratamento global de erros.</summary>
public static class ApiErrorHandlingApplicationBuilderExtensions
{
    /// <summary>
    /// Adiciona o exception handler e as status code pages (respostas 4xx/5xx sem corpo, como 404 de rota
    /// inexistente ou 401 do middleware de autenticação, passam a ter corpo <c>ApiResponse</c>).
    /// Chame no início do pipeline, antes de autenticação e dos endpoints. Requer <c>services.AddApiErrorHandling()</c>.
    /// </summary>
    public static IApplicationBuilder UseApiErrorHandling(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        return app;
    }
}
