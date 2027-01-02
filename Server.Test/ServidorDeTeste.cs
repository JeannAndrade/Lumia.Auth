using System.Data.Common;
using System.Net;
using System.Text.RegularExpressions;
using LumiaFoundation.Testing.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Configuration;
using Persistence.Context;
using Persistence.Entidades;
using Persistence.Extensions;
using Server.OpenId;

namespace Server.Test;

/// <summary>Servidor completo sobre um PostgreSQL de teste, com as migrations aplicadas.</summary>
internal static class ServidorDeTeste
{
    public const string Senha = "Senha-De-Teste-1";

    public static async Task<WebApplicationFactory<Program>> CriarAsync(
        PostgreSqlFixture banco, int tentativas = 1_000, string? arquivoDeSistemas = null)
    {
        var conexao = new DbConnectionStringBuilder { ConnectionString = banco.ConnectionString };
        var configuracao = new Dictionary<string, string?>
        {
            [VariaveisDoBanco.Host] = (string)conexao["Host"],
            [VariaveisDoBanco.Porta] = (string)conexao["Port"],
            [VariaveisDoBanco.Usuario] = (string)conexao["Username"],
            [VariaveisDoBanco.Senha] = (string)conexao["Password"],
            [VariaveisDoBanco.Banco] = (string)conexao["Database"]
        };

        // Em produção quem migra é o container "migrations". Aqui é antes de o servidor subir,
        // porque a subida já grava os sistemas no banco.
        using (var provider = new ServiceCollection()
            .AddLogging()
            .AddPersistence(new ConfigurationBuilder().AddInMemoryCollection(configuracao).Build())
            .BuildServiceProvider())
        using (var scope = provider.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();
        }

        var servidor = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            foreach (var (chave, valor) in configuracao)
                builder.UseSetting(chave, valor);

            builder.UseSetting("LimiteDeTentativas:Tentativas", tentativas.ToString());
            builder.UseSetting(Chaves.ChaveDaPasta, Directory.CreateTempSubdirectory("chaves").FullName);

            if (arquivoDeSistemas is not null)
            {
                builder.UseSetting(CatalogoDeSistemas.ChaveDoArquivo, arquivoDeSistemas);
                builder.UseSetting("SEGREDO_DE_TESTE", SistemasDeTeste.Segredo);
            }
        });

        return servidor;
    }

    public static HttpClient CriarNavegador(this WebApplicationFactory<Program> servidor) =>
        servidor.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>Abre a página para obter o token antiforgery e envia o formulário.</summary>
    public static async Task<HttpResponseMessage> EnviarAsync(
        this HttpClient navegador, string caminho, Dictionary<string, string> campos, string? paginaDoToken = null)
    {
        var html = await navegador.GetStringAsync(paginaDoToken ?? caminho);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(token.Success, "A página não trouxe o token antiforgery.");

        campos["__RequestVerificationToken"] = token.Groups[1].Value;
        return await navegador.PostAsync(caminho, new FormUrlEncodedContent(campos));
    }

    public static Task<HttpResponseMessage> RegistrarAsync(
        this HttpClient navegador, string usuario, string? email = null, string senha = Senha) =>
        navegador.EnviarAsync("/registrar", new()
        {
            ["Dados.Nome"] = "Maria",
            ["Dados.Sobrenome"] = "Silva",
            ["Dados.Usuario"] = usuario,
            ["Dados.Email"] = email ?? $"{usuario}@exemplo.test",
            ["Dados.Senha"] = senha,
            ["Dados.Confirmacao"] = senha
        });

    public static Task<HttpResponseMessage> EntrarAsync(
        this HttpClient navegador, string usuario, string senha = Senha, string caminho = "/entrar") =>
        navegador.EnviarAsync(caminho, new() { ["Dados.Usuario"] = usuario, ["Dados.Senha"] = senha });

    public static async Task<string> TextoAsync(this HttpResponseMessage resposta) =>
        WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync());

    public static async Task NoUsuarioAsync(
        this WebApplicationFactory<Program> servidor, string nome, Func<UserManager<Usuario>, Usuario, Task> acao)
    {
        using var scope = servidor.Services.CreateScope();
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var usuario = await usuarios.FindByNameAsync(nome);
        Assert.NotNull(usuario);
        await acao(usuarios, usuario);
    }
}
