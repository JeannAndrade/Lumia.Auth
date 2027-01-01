using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Threading.RateLimiting;
using LumiaFoundation.Logger.Contracts;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Server.Seguranca;

public class LimiteDeTentativasOptions
{
    public const string Secao = "LimiteDeTentativas";

    [Range(1, 10_000)]
    public int Tentativas { get; set; } = 10;

    [Range(1, 3_600)]
    public int JanelaSegundos { get; set; } = 60;
}

/// <summary>Limita, por IP, o envio dos formulários de login e registro.</summary>
public static class LimiteDeTentativas
{
    private static readonly PathString[] Formularios = ["/entrar", "/registrar"];

    public static IServiceCollection AdicionarLimiteDeTentativas(this IServiceCollection services)
    {
        services.AddOptions<LimiteDeTentativasOptions>()
            .BindConfiguration(LimiteDeTentativasOptions.Secao)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(Particionar);
            options.OnRejected = Rejeitar;
        });

        return services;
    }

    private static RateLimitPartition<string> Particionar(HttpContext context)
    {
        var limitada = HttpMethods.IsPost(context.Request.Method)
            && Formularios.Any(caminho => context.Request.Path.StartsWithSegments(caminho));

        if (!limitada)
            return RateLimitPartition.GetNoLimiter("livre");

        var limite = context.RequestServices.GetRequiredService<IOptions<LimiteDeTentativasOptions>>().Value;
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limite.Tentativas,
            Window = TimeSpan.FromSeconds(limite.JanelaSegundos),
            QueueLimit = 0
        });
    }

    private static async ValueTask Rejeitar(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        http.RequestServices.GetRequiredService<ILoggerManager>()
            .LogWarn($"Limite de tentativas excedido em {http.Request.Path} pelo IP {http.Connection.RemoteIpAddress}.");

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
            http.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(espera.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        http.Response.ContentType = "text/plain; charset=utf-8";
        await http.Response.WriteAsync("Muitas tentativas em pouco tempo. Aguarde um instante.", cancellationToken);
    }
}
