using Microsoft.AspNetCore.Identity;

namespace Persistence.Entidades;

/// <summary>Conta única de uma pessoa em todos os sistemas Lumia.</summary>
public class Usuario : IdentityUser
{
    public const int TamanhoMaximoDoNome = 100;

    public required string Nome { get; set; }

    public required string Sobrenome { get; set; }
}
