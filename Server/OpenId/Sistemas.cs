using System.Text.Json;

namespace Server.OpenId;

/// <summary>Um sistema Lumia: o site (cliente OpenID) e a API que recebe o token.</summary>
public sealed record Sistema(
    string Id,
    string Nome,
    string Api,
    string Segredo,
    IReadOnlyList<Uri> RedirectUris,
    IReadOnlyList<Uri> PostLogoutRedirectUris);

/// <summary>
/// Sistemas declarados no arquivo de configuração, que é a fonte da verdade.
/// O arquivo guarda apenas o nome da variável de cada segredo.
/// </summary>
public sealed class CatalogoDeSistemas
{
    public const string ChaveDoArquivo = "Sistemas:Arquivo";
    public const int TamanhoMinimoDoSegredo = 32;

    private readonly Dictionary<string, Sistema> _porId;

    private CatalogoDeSistemas(bool configurado, IEnumerable<Sistema> sistemas)
    {
        Configurado = configurado;
        _porId = sistemas.ToDictionary(s => s.Id, StringComparer.Ordinal);
    }

    /// <summary>Falso quando nenhum arquivo foi informado; o banco então não é alterado.</summary>
    public bool Configurado { get; }

    public IReadOnlyCollection<Sistema> Todos => _porId.Values;

    public Sistema? Buscar(string? id) => id is not null && _porId.TryGetValue(id, out var sistema) ? sistema : null;

    public static CatalogoDeSistemas Carregar(IConfiguration configuration)
    {
        var caminho = configuration[ChaveDoArquivo];
        if (string.IsNullOrWhiteSpace(caminho))
            return new CatalogoDeSistemas(false, []);

        if (!File.Exists(caminho))
            throw new InvalidOperationException($"Arquivo de sistemas não encontrado: {caminho}");

        var arquivo = JsonSerializer.Deserialize<Arquivo>(
            File.ReadAllText(caminho), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var sistemas = (arquivo?.Sistemas
                ?? throw new InvalidOperationException("O arquivo de sistemas precisa da lista \"Sistemas\"."))
            .Select(item => Converter(item, configuration))
            .ToList();

        Exigir(sistemas.Select(s => s.Id).Distinct().Count() == sistemas.Count, "Há sistemas com o mesmo Id.");
        Exigir(sistemas.Select(s => s.Api).Distinct().Count() == sistemas.Count, "Há sistemas com a mesma Api.");

        return new CatalogoDeSistemas(true, sistemas);
    }

    private static Sistema Converter(Item item, IConfiguration configuration)
    {
        Exigir(!string.IsNullOrWhiteSpace(item.Id), "Há um sistema sem Id.");
        Exigir(!string.IsNullOrWhiteSpace(item.Nome), $"Sistema '{item.Id}' sem Nome.");
        Exigir(!string.IsNullOrWhiteSpace(item.Api), $"Sistema '{item.Id}' sem Api.");
        Exigir(!string.IsNullOrWhiteSpace(item.VariavelDoSegredo), $"Sistema '{item.Id}' sem VariavelDoSegredo.");

        // A mensagem cita a variável, nunca o valor.
        var segredo = configuration[item.VariavelDoSegredo!];
        Exigir(segredo?.Length >= TamanhoMinimoDoSegredo,
            $"A variável '{item.VariavelDoSegredo}' está ausente ou tem menos de {TamanhoMinimoDoSegredo} caracteres.");

        var retornos = Enderecos(item.Id!, item.RedirectUris);
        Exigir(retornos.Count > 0, $"Sistema '{item.Id}' sem RedirectUris.");

        return new Sistema(item.Id!, item.Nome!, item.Api!, segredo!, retornos,
            Enderecos(item.Id!, item.PostLogoutRedirectUris));
    }

    private static List<Uri> Enderecos(string sistema, string[]? valores) =>
        (valores ?? []).Select(valor =>
        {
            // HTTP só em localhost, para desenvolvimento.
            Exigir(Uri.TryCreate(valor, UriKind.Absolute, out var uri)
                   && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)),
                $"Sistema '{sistema}': endereço inválido '{valor}' (use HTTPS).");
            return new Uri(valor);
        }).ToList();

    private static void Exigir(bool condicao, string mensagem)
    {
        if (!condicao)
            throw new InvalidOperationException(mensagem);
    }

    private sealed record Arquivo(List<Item>? Sistemas);

    private sealed record Item(
        string? Id,
        string? Nome,
        string? Api,
        string? VariavelDoSegredo,
        string[]? RedirectUris,
        string[]? PostLogoutRedirectUris);
}
