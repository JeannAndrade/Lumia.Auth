using System.Text.Json;

namespace Server.Test;

internal static class SistemasDeTeste
{
    public const string Segredo = "segredo-de-teste-com-mais-de-32-caracteres";

    public static object Sistema(string id) => new
    {
        Id = id,
        Nome = id,
        Api = $"{id}-api",
        VariavelDoSegredo = "SEGREDO_DE_TESTE",
        RedirectUris = new[] { Retorno(id) },
        PostLogoutRedirectUris = new[] { RetornoDaSaida(id) }
    };

    public static string Retorno(string id) => $"https://{id}.lumia.test/signin-oidc";

    public static string RetornoDaSaida(string id) => $"https://{id}.lumia.test/signout-callback-oidc";

    public static string Arquivo(params string[] ids)
    {
        var caminho = Path.GetTempFileName();
        File.WriteAllText(caminho, JsonSerializer.Serialize(new { Sistemas = ids.Select(Sistema) }));
        return caminho;
    }
}
