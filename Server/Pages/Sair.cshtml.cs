using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Persistence.Entidades;
using Server.OpenId;

namespace Server.Pages;

/// <summary>Só o POST encerra a sessão, para que um link de outro site não desconecte ninguém.</summary>
public class SairModel(
    SignInManager<Usuario> signInManager,
    UserManager<Usuario> userManager,
    RevogadorDeAcessos revogador) : PageModel
{
    public async Task<IActionResult> OnPostAsync()
    {
        // Sair vale para todos os sistemas: sem isso, cada site renovaria o acesso sozinho.
        var usuarioId = userManager.GetUserId(User);
        if (usuarioId is not null)
            await revogador.RevogarTudoAsync(usuarioId, HttpContext.RequestAborted);

        await signInManager.SignOutAsync();
        return RedirectToPage("/Entrar");
    }
}
