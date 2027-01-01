using System.Net;
using LumiaFoundation.Testing.Database;
using Server.Pages;

namespace Server.Test;

public class ContasTests(PostgreSqlFixture banco) : IClassFixture<PostgreSqlFixture>
{
    private static string NovoUsuario() => $"u{Guid.NewGuid():N}";

    [Fact]
    public async Task Registro_Valido_CriaAContaEJaDeixaConectado()
    {
        using var servidor = await ServidorDeTeste.CriarAsync(banco);
        var navegador = servidor.CriarNavegador();
        var usuario = NovoUsuario();

        var resposta = await navegador.RegistrarAsync(usuario);

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Contains(usuario, await navegador.GetStringAsync("/"));
    }

    [Fact]
    public async Task Registro_ComUsuarioOuEmailRepetido_MostraOMotivo()
    {
        using var servidor = await ServidorDeTeste.CriarAsync(banco);
        var usuario = NovoUsuario();
        await servidor.CriarNavegador().RegistrarAsync(usuario);

        var mesmoNome = await servidor.CriarNavegador().RegistrarAsync(usuario, email: "outro@exemplo.test");
        var mesmoEmail = await servidor.CriarNavegador().RegistrarAsync(NovoUsuario(), email: $"{usuario}@exemplo.test");

        Assert.Contains("nome de usuário já está em uso", await mesmoNome.TextoAsync());
        Assert.Contains("e-mail já está em uso", await mesmoEmail.TextoAsync());
    }

    [Fact]
    public async Task Registro_ComSenhaFraca_MostraAsRegras()
    {
        using var servidor = await ServidorDeTeste.CriarAsync(banco);

        var resposta = await servidor.CriarNavegador().RegistrarAsync(NovoUsuario(), senha: "fraca");

        var texto = await resposta.TextoAsync();
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("pelo menos 10 caracteres", texto);
        Assert.Contains("letra maiúscula", texto);
    }

    [Theory]
    [InlineData("/entrar", "/")]
    [InlineData("/entrar?returnUrl=%2Fsair", "/sair")]
    [InlineData("/entrar?returnUrl=https%3A%2F%2Fmalicioso.test", "/")]
    public async Task Login_Correto_RedirecionaSomenteParaDentroDoServidor(string caminho, string destino)
    {
        using var servidor = await ServidorDeTeste.CriarAsync(banco);
        var usuario = NovoUsuario();
        await servidor.CriarNavegador().RegistrarAsync(usuario);

        var resposta = await servidor.CriarNavegador().EntrarAsync(usuario, caminho: caminho);

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal(destino, resposta.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Login_AposTresSenhasErradas_BloqueiaPorTrintaMinutos()
    {
        using var servidor = await ServidorDeTeste.CriarAsync(banco);
        var usuario = NovoUsuario();
        await servidor.CriarNavegador().RegistrarAsync(usuario);
        var navegador = servidor.CriarNavegador();

        for (var tentativa = 0; tentativa < 3; tentativa++)
        {
            var errada = await navegador.EntrarAsync(usuario, "Senha-Errada-1");
            Assert.Contains(EntrarModel.MensagemDeFalha, await errada.TextoAsync());
        }

        var comSenhaCerta = await navegador.EntrarAsync(usuario);

        Assert.Equal(HttpStatusCode.OK, comSenhaCerta.StatusCode);
        Assert.Contains(EntrarModel.MensagemDeFalha, await comSenhaCerta.TextoAsync());

        await servidor.NoUsuarioAsync(usuario, async (usuarios, conta) =>
        {
            var fim = await usuarios.GetLockoutEndDateAsync(conta);
            Assert.InRange(fim!.Value - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(28), TimeSpan.FromMinutes(30));

            // Simula o fim do prazo sem esperar 30 minutos.
            await usuarios.SetLockoutEndDateAsync(conta, DateTimeOffset.UtcNow.AddSeconds(-1));
        });

        var depoisDoPrazo = await navegador.EntrarAsync(usuario);
        Assert.Equal(HttpStatusCode.Redirect, depoisDoPrazo.StatusCode);
    }

    [Fact]
    public async Task Login_ComUsuarioInexistente_UsaAMesmaMensagem()
    {
        using var servidor = await ServidorDeTeste.CriarAsync(banco);

        var resposta = await servidor.CriarNavegador().EntrarAsync(NovoUsuario());

        Assert.Contains(EntrarModel.MensagemDeFalha, await resposta.TextoAsync());
    }

    [Fact]
    public async Task Sair_EncerraASessao()
    {
        using var servidor = await ServidorDeTeste.CriarAsync(banco);
        var navegador = servidor.CriarNavegador();
        await navegador.RegistrarAsync(NovoUsuario());

        await navegador.EnviarAsync("/sair", new());
        var resposta = await navegador.GetAsync("/");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Contains("/entrar", resposta.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Formulario_SemTokenAntiforgery_ERecusado()
    {
        using var servidor = await ServidorDeTeste.CriarAsync(banco);

        var resposta = await servidor.CriarNavegador().PostAsync("/entrar", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["Dados.Usuario"] = "alguem", ["Dados.Senha"] = "x" }));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task LimiteDeTentativas_Excedido_Responde429SomenteNoEnvio()
    {
        using var servidor = await ServidorDeTeste.CriarAsync(banco, tentativas: 3);
        var navegador = servidor.CriarNavegador();

        for (var tentativa = 0; tentativa < 3; tentativa++)
            Assert.Equal(HttpStatusCode.OK, (await navegador.EntrarAsync(NovoUsuario())).StatusCode);

        var excedida = await navegador.EntrarAsync(NovoUsuario());
        var leitura = await navegador.GetAsync("/entrar");

        Assert.Equal(HttpStatusCode.TooManyRequests, excedida.StatusCode);
        Assert.NotNull(excedida.Headers.RetryAfter);
        Assert.Equal(HttpStatusCode.OK, leitura.StatusCode);
    }
}
