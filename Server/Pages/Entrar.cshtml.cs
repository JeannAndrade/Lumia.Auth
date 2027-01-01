using System.ComponentModel.DataAnnotations;
using LumiaFoundation.Logger.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Persistence.Entidades;

namespace Server.Pages;

public class EntrarModel(SignInManager<Usuario> signInManager, ILoggerManager logger) : PageModel
{
    // Uma só mensagem para todos os casos: não revela se o usuário existe.
    public const string MensagemDeFalha = "Usuário ou senha inválidos, ou conta temporariamente bloqueada.";

    [BindProperty]
    public Formulario Dados { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var resultado = await signInManager.PasswordSignInAsync(
            Dados.Usuario, Dados.Senha, isPersistent: false, lockoutOnFailure: true);

        if (resultado.Succeeded)
            return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/");

        // O nome digitado não vai para o log: às vezes a pessoa digita a senha nesse campo.
        logger.LogWarn(resultado.IsLockedOut
            ? "Login recusado: conta bloqueada."
            : "Login recusado: usuário ou senha inválidos.");

        ModelState.AddModelError(string.Empty, MensagemDeFalha);
        return Page();
    }

    public class Formulario
    {
        [Display(Name = "Nome de usuário")]
        [Required(ErrorMessage = "Informe o nome de usuário.")]
        public string Usuario { get; set; } = "";

        [Display(Name = "Senha")]
        [DataType(DataType.Password)]
        [Required(ErrorMessage = "Informe a senha.")]
        public string Senha { get; set; } = "";
    }
}
