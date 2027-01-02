using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Server.OpenId;

/// <summary>
/// Chaves RSA do servidor, geradas na primeira subida e mantidas num volume.
/// Perdê-las apenas obriga todos a entrar de novo.
/// </summary>
public static class Chaves
{
    public const string ChaveDaPasta = "Chaves:Pasta";

    public static RsaSecurityKey CarregarOuCriar(string pasta, string nome)
    {
        Directory.CreateDirectory(pasta);
        var caminho = Path.Combine(pasta, $"{nome}.pem");

        if (!File.Exists(caminho))
            Criar(caminho);

        var rsa = RSA.Create();
        rsa.ImportFromPem(File.ReadAllText(caminho));
        return new RsaSecurityKey(rsa);
    }

    private static void Criar(string caminho)
    {
        using var rsa = RSA.Create(3072);

        var opcoes = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
            opcoes.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        // Grava à parte e renomeia, para nunca deixar uma chave pela metade.
        var temporario = $"{caminho}.{Guid.NewGuid():N}.tmp";
        using (var escritor = new StreamWriter(temporario, opcoes))
            escritor.Write(rsa.ExportPkcs8PrivateKeyPem());

        File.Move(temporario, caminho);
    }
}
