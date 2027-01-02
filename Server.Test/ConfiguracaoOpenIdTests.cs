using Microsoft.Extensions.Configuration;
using Server.OpenId;

namespace Server.Test;

public class ConfiguracaoOpenIdTests
{
    private static IConfiguration Configuracao(string arquivo, string? segredo) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [CatalogoDeSistemas.ChaveDoArquivo] = arquivo,
            ["SEGREDO_DE_TESTE"] = segredo
        }).Build();

    [Theory]
    [InlineData(null)]
    [InlineData("curto")]
    public void Catalogo_SemSegredoForte_FalhaCitandoAVariavel(string? segredo)
    {
        var excecao = Assert.Throws<InvalidOperationException>(() => CatalogoDeSistemas.Carregar(
            Configuracao(SistemasDeTeste.Arquivo("vault"), segredo)));

        Assert.Contains("SEGREDO_DE_TESTE", excecao.Message);
    }

    [Fact]
    public void Catalogo_ComSistemaRepetido_Falha() =>
        Assert.Throws<InvalidOperationException>(() => CatalogoDeSistemas.Carregar(
            Configuracao(SistemasDeTeste.Arquivo("vault", "vault"), SistemasDeTeste.Segredo)));

    [Fact]
    public void Catalogo_ComRetornoEmHttpForaDoLocalhost_Falha()
    {
        var arquivo = SistemasDeTeste.Arquivo("vault");
        File.WriteAllText(arquivo, File.ReadAllText(arquivo).Replace("https://", "http://"));

        Assert.Throws<InvalidOperationException>(() => CatalogoDeSistemas.Carregar(
            Configuracao(arquivo, SistemasDeTeste.Segredo)));
    }

    [Fact]
    public void Chave_EhReaproveitadaNaProximaSubida()
    {
        var pasta = Directory.CreateTempSubdirectory("chaves").FullName;

        var primeira = Chaves.CarregarOuCriar(pasta, "assinatura").Rsa.ExportSubjectPublicKeyInfo();
        var segunda = Chaves.CarregarOuCriar(pasta, "assinatura").Rsa.ExportSubjectPublicKeyInfo();

        Assert.Equal(primeira, segunda);
    }
}
