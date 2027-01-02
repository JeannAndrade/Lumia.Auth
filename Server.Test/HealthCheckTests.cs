using System.Data.Common;
using System.Net;
using LumiaFoundation.Testing.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Persistence.Configuration;

namespace Server.Test;

public class HealthCheckTests(PostgreSqlFixture banco) : IClassFixture<PostgreSqlFixture>
{
    private WebApplicationFactory<Program> CriarServidor(string? porta = null)
    {
        var conexao = new DbConnectionStringBuilder { ConnectionString = banco.ConnectionString };

        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Chaves:Pasta", Directory.CreateTempSubdirectory("chaves").FullName);
            builder.UseSetting(VariaveisDoBanco.Host, (string)conexao["Host"]);
            builder.UseSetting(VariaveisDoBanco.Porta, porta ?? (string)conexao["Port"]);
            builder.UseSetting(VariaveisDoBanco.Usuario, (string)conexao["Username"]);
            builder.UseSetting(VariaveisDoBanco.Senha, (string)conexao["Password"]);
            builder.UseSetting(VariaveisDoBanco.Banco, (string)conexao["Database"]);
        });
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Saude_ComBancoDisponivel_Responde200(string caminho)
    {
        using var servidor = CriarServidor();

        var resposta = await servidor.CreateClient().GetAsync(caminho);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Saude_SemBanco_ContinuaVivoMasNaoPronto()
    {
        using var servidor = CriarServidor(porta: "1");
        var cliente = servidor.CreateClient();

        var vivo = await cliente.GetAsync("/health/live");
        var pronto = await cliente.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, vivo.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, pronto.StatusCode);
    }
}
