using System.Data.Common;
using LumiaFoundation.Testing.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Configuration;
using Persistence.Context;
using Persistence.Extensions;

namespace Persistence.Test;

public class MigrationsTests(PostgreSqlFixture banco) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task Migrations_AplicamEAcompanhamOModelo()
    {
        var conexao = new DbConnectionStringBuilder { ConnectionString = banco.ConnectionString };
        var configuracao = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [VariaveisDoBanco.Host] = (string)conexao["Host"],
            [VariaveisDoBanco.Porta] = (string)conexao["Port"],
            [VariaveisDoBanco.Usuario] = (string)conexao["Username"],
            [VariaveisDoBanco.Senha] = (string)conexao["Password"],
            [VariaveisDoBanco.Banco] = (string)conexao["Database"]
        }).Build();

        using var provider = new ServiceCollection().AddLogging().AddPersistence(configuracao).BuildServiceProvider();
        using var scope = provider.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

        await contexto.Database.MigrateAsync();

        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
        Assert.False(contexto.Database.HasPendingModelChanges(), "O modelo mudou e falta gerar a migration.");
    }
}
