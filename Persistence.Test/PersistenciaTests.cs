using System.Data.Common;
using LumiaFoundation.Testing.Database;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Configuration;
using Persistence.Context;
using Persistence.Extensions;

namespace Persistence.Test;

public class PersistenciaTests(PostgreSqlFixture banco) : IClassFixture<PostgreSqlFixture>
{
    private Dictionary<string, string?> Variaveis()
    {
        var conexao = new DbConnectionStringBuilder { ConnectionString = banco.ConnectionString };

        return new Dictionary<string, string?>
        {
            [VariaveisDoBanco.Host] = (string)conexao["Host"],
            [VariaveisDoBanco.Porta] = (string)conexao["Port"],
            [VariaveisDoBanco.Usuario] = (string)conexao["Username"],
            [VariaveisDoBanco.Senha] = (string)conexao["Password"],
            [VariaveisDoBanco.Banco] = (string)conexao["Database"]
        };
    }

    private static IConfiguration Configuracao(Dictionary<string, string?> valores) =>
        new ConfigurationBuilder().AddInMemoryCollection(valores).Build();

    [Fact]
    public async Task AddPersistence_ComVariaveisValidas_ConectaNoBanco()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPersistence(Configuracao(Variaveis()));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

        Assert.True(await contexto.Database.CanConnectAsync());
    }

    [Theory]
    [InlineData(VariaveisDoBanco.Host)]
    [InlineData(VariaveisDoBanco.Porta)]
    [InlineData(VariaveisDoBanco.Usuario)]
    [InlineData(VariaveisDoBanco.Senha)]
    [InlineData(VariaveisDoBanco.Banco)]
    public void AddPersistence_SemVariavelObrigatoria_FalhaDizendoQual(string variavel)
    {
        var valores = Variaveis();
        valores.Remove(variavel);

        var excecao = Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddPersistence(Configuracao(valores)));

        Assert.Contains(variavel, excecao.Message);
    }
}
