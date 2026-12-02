using BuildingBlocks.Core.AspNetCore;
using BuildingBlocks.Core.AspNetCore.ErrorHandling;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

// Namespace de DI para que as extensões apareçam sem "using" extra no Program.cs.
#pragma warning disable IDE0130
namespace Microsoft.Extensions.DependencyInjection;
#pragma warning restore IDE0130

/// <summary>Registro do tratamento global de erros.</summary>
public static class ApiErrorHandlingServiceCollectionExtensions
{
    /// <summary>
    /// Registra o tratamento global de erros no formato <c>ApiResponse</c>:
    /// <list type="bullet">
    /// <item>exceções → status pelo tipo (<c>AppException</c> e derivadas, mapeamentos customizados; demais → 500);</item>
    /// <item>ModelState inválido e erros sem corpo de controllers <c>[ApiController]</c>;</item>
    /// <item>todo ProblemDetails do ASP.NET Core (validação de Minimal APIs, status code pages, <c>Results.Problem</c>).</item>
    /// </list>
    /// Use junto com <c>app.UseApiErrorHandling()</c>.
    /// </summary>
    public static IServiceCollection AddApiErrorHandling(this IServiceCollection services, Action<ApiErrorHandlingOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = services.AddOptions<ApiErrorHandlingOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        services.AddExceptionHandler<ApiExceptionHandler>();

        // O primeiro writer que aceitar o ProblemDetails é usado: o nosso entra antes dos writers padrão
        // (inclusive se AddProblemDetails/AddControllers já tiverem sido chamados).
        if (!services.Any(d => d.ImplementationType == typeof(ApiResponseProblemDetailsWriter)))
        {
            services.Insert(0, ServiceDescriptor.Singleton<IProblemDetailsWriter, ApiResponseProblemDetailsWriter>());
        }

        services.AddProblemDetails();

        // MVC (só tem efeito se o serviço usar controllers). PostConfigure roda depois da configuração padrão do MVC.
        services.Replace(ServiceDescriptor.Singleton<IClientErrorFactory, ApiResponseClientErrorFactory>());
        services.AddOptions<ApiBehaviorOptions>()
            .PostConfigure<IOptions<ApiErrorHandlingOptions>>((behavior, errorOptions) =>
                behavior.InvalidModelStateResponseFactory = context =>
                    InvalidModelStateResponse.Create(context, errorOptions.Value.ValidationErrorMessage));

        return services;
    }
}
