using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LumiaFoundation.Testing.Database;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server;

namespace Server.Test;

public class OpenIdTests(PostgreSqlFixture banco) : IClassFixture<PostgreSqlFixture>
{
    private const string Emissor = "https://auth.lumia.internal";

    private static string NovoUsuario() => $"u{Guid.NewGuid():N}";

    private Task<WebApplicationFactory<Program>> CriarServidorAsync(params string[] sistemas) =>
        ServidorDeTeste.CriarAsync(banco,
            arquivoDeSistemas: SistemasDeTeste.Arquivo(sistemas.Length > 0 ? sistemas : ["vault", "outro"]));

    private static HttpClient Navegador(WebApplicationFactory<Program> servidor) =>
        servidor.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(Emissor),
            AllowAutoRedirect = false
        });

    private static async Task<HttpClient> NavegadorConectadoAsync(
        WebApplicationFactory<Program> servidor, string usuario)
    {
        var navegador = Navegador(servidor);
        await navegador.RegistrarAsync(usuario);
        return navegador;
    }

    private static (string Endereco, string Verificador) PedidoDeAutorizacao(string sistema, bool comPkce = true)
    {
        var verificador = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var parametros = new Dictionary<string, string?>
        {
            ["client_id"] = sistema,
            ["redirect_uri"] = SistemasDeTeste.Retorno(sistema),
            ["response_type"] = "code",
            ["scope"] = "openid profile email offline_access",
            ["state"] = "estado"
        };

        if (comPkce)
        {
            parametros["code_challenge"] =
                Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verificador)));
            parametros["code_challenge_method"] = "S256";
        }

        return (QueryHelpers.AddQueryString("/connect/authorize", parametros), verificador);
    }

    private static string Parametro(Uri endereco, string nome) =>
        QueryHelpers.ParseQuery(endereco.Query)[nome].ToString();

    private static async Task<(HttpStatusCode Status, JsonElement Corpo)> PedirTokenAsync(
        HttpClient cliente, string sistema, Dictionary<string, string> campos, string? segredo = null)
    {
        campos["client_id"] = sistema;
        campos["client_secret"] = segredo ?? SistemasDeTeste.Segredo;

        var resposta = await cliente.PostAsync("/connect/token", new FormUrlEncodedContent(campos));
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        return (resposta.StatusCode, json.RootElement.Clone());
    }

    private static async Task<(string Codigo, string Verificador)> AutorizarAsync(HttpClient navegador, string sistema)
    {
        var (endereco, verificador) = PedidoDeAutorizacao(sistema);
        var resposta = await navegador.GetAsync(endereco);

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.StartsWith(SistemasDeTeste.Retorno(sistema), resposta.Headers.Location!.OriginalString);
        return (Parametro(resposta.Headers.Location, "code"), verificador);
    }

    private static Dictionary<string, string> Troca(string sistema, string codigo, string verificador) => new()
    {
        ["grant_type"] = "authorization_code",
        ["code"] = codigo,
        ["code_verifier"] = verificador,
        ["redirect_uri"] = SistemasDeTeste.Retorno(sistema)
    };

    private static async Task<JsonElement> EntrarNoSistemaAsync(HttpClient navegador, string sistema)
    {
        var (codigo, verificador) = await AutorizarAsync(navegador, sistema);
        var (status, tokens) = await PedirTokenAsync(navegador, sistema, Troca(sistema, codigo, verificador));

        Assert.Equal(HttpStatusCode.OK, status);
        return tokens;
    }

    private static Task<(HttpStatusCode Status, JsonElement Corpo)> RenovarAsync(
        HttpClient navegador, string sistema, JsonElement tokens) =>
        PedirTokenAsync(navegador, sistema, new()
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = tokens.GetProperty("refresh_token").GetString()!
        });

    [Fact]
    public async Task TokenDeAcesso_ValidaComAChavePublicaELevaSoOMinimo()
    {
        using var servidor = await CriarServidorAsync();
        var usuario = NovoUsuario();
        var navegador = await NavegadorConectadoAsync(servidor, usuario);

        var tokens = await EntrarNoSistemaAsync(navegador, "vault");

        var descoberta = JsonDocument.Parse(
            await navegador.GetStringAsync("/.well-known/openid-configuration")).RootElement;
        var jwks = await navegador.GetStringAsync(new Uri(descoberta.GetProperty("jwks_uri").GetString()!).PathAndQuery);
        Assert.DoesNotContain("\"d\":", jwks.Replace(" ", ""));

        var texto = tokens.GetProperty("access_token").GetString()!;
        var validacao = await new JsonWebTokenHandler().ValidateTokenAsync(texto, new TokenValidationParameters
        {
            ValidIssuer = descoberta.GetProperty("issuer").GetString(),
            ValidAudience = "vault-api",
            IssuerSigningKeys = new JsonWebKeySet(jwks).GetSigningKeys()
        });
        Assert.True(validacao.IsValid, validacao.Exception?.Message);

        var token = new JsonWebToken(texto);
        Assert.Equal("RS256", token.Alg);
        Assert.Equal(["vault-api"], token.Audiences);
        Assert.Equal(usuario, token.GetClaim("preferred_username").Value);
        Assert.DoesNotContain(token.Claims, c => c.Type is "name" or "email" or "role");
        Assert.InRange(token.ValidTo - token.ValidFrom, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));

        await servidor.NoUsuarioAsync(usuario, (_, conta) =>
        {
            Assert.Equal(conta.Id, token.Subject);
            return Task.CompletedTask;
        });

        var identidade = new JsonWebToken(tokens.GetProperty("id_token").GetString()!);
        Assert.Equal("Maria Silva", identidade.GetClaim("name").Value);
        Assert.Equal($"{usuario}@exemplo.test", identidade.GetClaim("email").Value);
    }

    [Fact]
    public async Task CadaSistema_RecebeTokenSoParaASuaApi()
    {
        using var servidor = await CriarServidorAsync();
        var navegador = await NavegadorConectadoAsync(servidor, NovoUsuario());

        var tokens = await EntrarNoSistemaAsync(navegador, "outro");

        var token = new JsonWebToken(tokens.GetProperty("access_token").GetString()!);
        Assert.Equal(["outro-api"], token.Audiences);
    }

    [Fact]
    public async Task Autorizacao_SemSessao_PassaPeloLoginEVolta()
    {
        using var servidor = await CriarServidorAsync();
        var usuario = NovoUsuario();
        await Navegador(servidor).RegistrarAsync(usuario);
        var navegador = Navegador(servidor);
        var (endereco, _) = PedidoDeAutorizacao("vault");

        var desafio = await navegador.GetAsync(endereco);
        Assert.Equal("/entrar", desafio.Headers.Location!.AbsolutePath);

        var login = await navegador.EntrarAsync(usuario, caminho: desafio.Headers.Location.PathAndQuery);
        var autorizacao = await navegador.GetAsync(login.Headers.Location!.OriginalString);

        Assert.NotEmpty(Parametro(autorizacao.Headers.Location!, "code"));
    }

    [Fact]
    public async Task Autorizacao_SemPkce_ERecusada()
    {
        using var servidor = await CriarServidorAsync();
        var navegador = await NavegadorConectadoAsync(servidor, NovoUsuario());

        var resposta = await navegador.GetAsync(PedidoDeAutorizacao("vault", comPkce: false).Endereco);

        var destino = resposta.Headers.Location?.OriginalString ?? await resposta.Content.ReadAsStringAsync();
        Assert.Contains("invalid_request", destino);
        Assert.DoesNotContain("code=", destino);
    }

    [Fact]
    public async Task Troca_ComSegredoOuVerificadorErrado_ERecusada()
    {
        using var servidor = await CriarServidorAsync();
        var navegador = await NavegadorConectadoAsync(servidor, NovoUsuario());
        var (codigo, verificador) = await AutorizarAsync(navegador, "vault");

        var segredoErrado = await PedirTokenAsync(
            navegador, "vault", Troca("vault", codigo, verificador), segredo: new string('x', 40));
        var verificadorErrado = await PedirTokenAsync(
            navegador, "vault", Troca("vault", codigo, new string('y', 43)));

        Assert.Equal("invalid_client", segredoErrado.Corpo.GetProperty("error").GetString());
        Assert.Equal("invalid_grant", verificadorErrado.Corpo.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Refresh_RenovaOAcesso()
    {
        using var servidor = await CriarServidorAsync();
        var navegador = await NavegadorConectadoAsync(servidor, NovoUsuario());
        var tokens = await EntrarNoSistemaAsync(navegador, "vault");

        var (status, novos) = await RenovarAsync(navegador, "vault", tokens);

        Assert.Equal(HttpStatusCode.OK, status);
        var token = new JsonWebToken(novos.GetProperty("access_token").GetString()!);
        Assert.Equal(["vault-api"], token.Audiences);
    }

    [Fact]
    public async Task SairNaTelaDoServidor_InvalidaOsRefreshTokensDeTodosOsSistemas()
    {
        using var servidor = await CriarServidorAsync();
        var navegador = await NavegadorConectadoAsync(servidor, NovoUsuario());
        var doVault = await EntrarNoSistemaAsync(navegador, "vault");
        var doOutro = await EntrarNoSistemaAsync(navegador, "outro");

        await navegador.EnviarAsync("/sair", new());

        Assert.Equal("invalid_grant",
            (await RenovarAsync(navegador, "vault", doVault)).Corpo.GetProperty("error").GetString());
        Assert.Equal("invalid_grant",
            (await RenovarAsync(navegador, "outro", doOutro)).Corpo.GetProperty("error").GetString());
    }

    [Fact]
    public async Task SairPeloSistema_ComIdToken_EncerraASessaoEVoltaAoSite()
    {
        using var servidor = await CriarServidorAsync();
        var navegador = await NavegadorConectadoAsync(servidor, NovoUsuario());
        var tokens = await EntrarNoSistemaAsync(navegador, "vault");

        var resposta = await navegador.GetAsync(QueryHelpers.AddQueryString("/connect/logout",
            new Dictionary<string, string?>
            {
                ["id_token_hint"] = tokens.GetProperty("id_token").GetString(),
                ["post_logout_redirect_uri"] = SistemasDeTeste.RetornoDaSaida("vault")
            }));

        Assert.StartsWith(SistemasDeTeste.RetornoDaSaida("vault"), resposta.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.Redirect, (await navegador.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await RenovarAsync(navegador, "vault", tokens)).Status);
    }

    [Fact]
    public async Task SairSemIdToken_PedeConfirmacaoEMantemASessao()
    {
        using var servidor = await CriarServidorAsync();
        var navegador = await NavegadorConectadoAsync(servidor, NovoUsuario());

        var resposta = await navegador.GetAsync("/connect/logout");

        Assert.Equal("/sair", resposta.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await navegador.GetAsync("/")).StatusCode);
    }

    [Fact]
    public async Task RefreshToken_ValeSeteDiasSemProrrogacao()
    {
        using var servidor = await CriarServidorAsync();

        var opcoes = servidor.Services.GetRequiredService<IOptionsMonitor<OpenIddictServerOptions>>().CurrentValue;

        Assert.Equal(TimeSpan.FromDays(7), opcoes.RefreshTokenLifetime);
        Assert.True(opcoes.DisableSlidingRefreshTokenExpiration);
    }

    [Fact]
    public async Task SistemaRemovidoDoArquivo_DeixaDeExistir()
    {
        using (await CriarServidorAsync("vault", "antigo")) { }

        using var servidor = await CriarServidorAsync("vault");
        using var scope = servidor.Services.CreateScope();
        var aplicacoes = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();

        Assert.NotNull(await aplicacoes.FindByClientIdAsync("vault"));
        Assert.Null(await aplicacoes.FindByClientIdAsync("antigo"));
    }
}
