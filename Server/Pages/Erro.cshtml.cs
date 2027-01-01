using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Server.Pages;

// Sem antiforgery: a página também é executada quando um POST falha.
[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, NoStore = true)]
public class ErroModel : PageModel;
