using LumiaFoundation.Logger.Contracts;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Server.Comandos;

/// <summary>Comando <c>migrar</c>: aplica as migrations pendentes e encerra.</summary>
public static class MigrarBanco
{
    public const string Nome = "migrar";

    public static async Task ExecutarAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerManager>();

        var pendentes = (await contexto.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        await contexto.Database.MigrateAsync(cancellationToken);

        logger.LogInfo($"Banco atualizado. Migrations aplicadas: {pendentes.Count}.");
    }
}
