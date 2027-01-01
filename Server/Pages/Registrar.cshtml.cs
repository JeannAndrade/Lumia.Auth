using System.ComponentModel.DataAnnotations;
using LumiaFoundation.Logger.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Persistence.Entidades;

namespace Server.Pages;

public class RegistrarModel(
    UserManager<Usuario> userManager,
    SignInManager<Usuario> signInManager,
    ILoggerManager logger) : PageModel
{
    [BindProperty]
    public Formulario Dados { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var usuario = new Usuario
        {
            Nome = Dados.Nome,
            Sobrenome = Dados.Sobrenome,
            UserName = Dados.Usuario,
            Email = Dados.Email,
            PhoneNumber = Dados.Telefone
        };

        var resultado = await userManager.CreateAsync(usuario, Dados.Senha);

        if (!resultado.Succeeded)
        {
            foreach (var erro in resultado.Errors)
                ModelState.AddModelError(string.Empty, erro.Description);

            return Page();
        }

        logger.LogInfo($"Conta {usuario.Id} criada.");
        await signInManager.SignInAsync(usuario, isPersistent: false);

        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/");
    }

    public class Formulario
    {
        [Display(Name = "Nome")]
        [Required(ErrorMessage = "Informe o nome.")]
        [StringLength(Persistence.Entidades.Usuario.TamanhoMaximoDoNome, ErrorMessage = "Nome longo demais.")]
        public string Nome { get; set; } = "";

        [Display(Name = "Sobrenome")]
        [Required(ErrorMessage = "Informe o sobrenome.")]
        [StringLength(Persistence.Entidades.Usuario.TamanhoMaximoDoNome, ErrorMessage = "Sobrenome longo demais.")]
        public string Sobrenome { get; set; } = "";

        [Display(Name = "Nome de usuário")]
        [Required(ErrorMessage = "Informe o nome de usuário.")]
        [StringLength(256, ErrorMessage = "Nome de usuário longo demais.")]
        public string Usuario { get; set; } = "";

        [Display(Name = "E-mail")]
        [Required(ErrorMessage = "Informe o e-mail.")]
        [EmailAddress(ErrorMessage = "E-mail inválido.")]
        [StringLength(256, ErrorMessage = "E-mail longo demais.")]
        public string Email { get; set; } = "";

        [Display(Name = "Telefone (opcional)")]
        [StringLength(30, ErrorMessage = "Telefone longo demais.")]
        public string? Telefone { get; set; }

        [Display(Name = "Senha")]
        [DataType(DataType.Password)]
        [Required(ErrorMessage = "Informe a senha.")]
        public string Senha { get; set; } = "";

        [Display(Name = "Confirme a senha")]
        [DataType(DataType.Password)]
        [Compare(nameof(Senha), ErrorMessage = "As senhas não conferem.")]
        public string Confirmacao { get; set; } = "";
    }
}
