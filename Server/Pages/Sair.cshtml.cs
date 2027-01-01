using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Persistence.Entidades;

namespace Server.Pages;

/// <summary>Só o POST encerra a sessão, para que um link de outro site não desconecte ninguém.</summary>
public class SairModel(SignInManager<Usuario> signInManager) : PageModel
{
    public async Task<IActionResult> OnPostAsync()
    {
        await signInManager.SignOutAsync();
        return RedirectToPage("/Entrar");
    }
}
