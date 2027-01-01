using Microsoft.AspNetCore.Identity;

namespace Server.Contas;

/// <summary>Mensagens do Identity que podem aparecer no registro.</summary>
public class DescritorDeErrosEmPortugues : IdentityErrorDescriber
{
    private static IdentityError Erro(string codigo, string descricao) => new() { Code = codigo, Description = descricao };

    public override IdentityError DefaultError() =>
        Erro(nameof(DefaultError), "Não foi possível concluir a operação.");

    public override IdentityError ConcurrencyFailure() =>
        Erro(nameof(ConcurrencyFailure), "Os dados foram alterados por outra operação. Tente novamente.");

    public override IdentityError DuplicateUserName(string userName) =>
        Erro(nameof(DuplicateUserName), "Este nome de usuário já está em uso.");

    public override IdentityError DuplicateEmail(string email) =>
        Erro(nameof(DuplicateEmail), "Este e-mail já está em uso.");

    public override IdentityError InvalidUserName(string? userName) =>
        Erro(nameof(InvalidUserName), "O nome de usuário aceita letras sem acento, números e os símbolos - . _ @ +");

    public override IdentityError InvalidEmail(string? email) =>
        Erro(nameof(InvalidEmail), "E-mail inválido.");

    public override IdentityError PasswordTooShort(int length) =>
        Erro(nameof(PasswordTooShort), $"A senha deve ter pelo menos {length} caracteres.");

    public override IdentityError PasswordRequiresDigit() =>
        Erro(nameof(PasswordRequiresDigit), "A senha deve ter pelo menos um número.");

    public override IdentityError PasswordRequiresLower() =>
        Erro(nameof(PasswordRequiresLower), "A senha deve ter pelo menos uma letra minúscula.");

    public override IdentityError PasswordRequiresUpper() =>
        Erro(nameof(PasswordRequiresUpper), "A senha deve ter pelo menos uma letra maiúscula.");

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Erro(nameof(PasswordRequiresNonAlphanumeric), "A senha deve ter pelo menos um símbolo.");
}
