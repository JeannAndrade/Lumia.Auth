using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using Persistence.Entidades;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Server.OpenId;

public static class EndpointsOpenId
{
    public const string Autorizacao = "/connect/authorize";
    public const string Token = "/connect/token";
    public const string Saida = "/connect/logout";
    public const string Revogacao = "/connect/revoke";

    private const string EsquemaOpenId = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme;

    public static void MapearOpenId(this IEndpointRouteBuilder app)
    {
        app.MapMethods(Autorizacao, [HttpMethods.Get, HttpMethods.Post], AutorizarAsync);
        app.MapPost(Token, EmitirTokenAsync);
        app.MapMethods(Saida, [HttpMethods.Get, HttpMethods.Post], SairAsync);
    }

    private static async Task<IResult> AutorizarAsync(
        HttpContext http,
        UserManager<Usuario> usuarios,
        SignInManager<Usuario> sessoes,
        CatalogoDeSistemas catalogo)
    {
        var pedido = ObterPedido(http);

        var sessao = await http.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        var usuario = sessao.Succeeded ? await usuarios.GetUserAsync(sessao.Principal) : null;

        if (usuario is null || !await sessoes.CanSignInAsync(usuario))
        {
            if (pedido.HasPromptValue(PromptValues.None))
                return Recusar(Errors.LoginRequired, "É preciso entrar.");

            var parametros = http.Request.HasFormContentType
                ? (await http.Request.ReadFormAsync(http.RequestAborted)).ToList()
                : http.Request.Query.ToList();

            // Depois do login, a pessoa volta para este mesmo pedido.
            return Results.Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = http.Request.PathBase + http.Request.Path + QueryString.Create(parametros)
                },
                [IdentityConstants.ApplicationScheme]);
        }

        var sistema = catalogo.Buscar(pedido.ClientId);
        if (sistema is null)
            return Recusar(Errors.UnauthorizedClient, "Sistema não registrado.");

        var identidade = new ClaimsIdentity(
            TokenValidationParameters.DefaultAuthenticationType, Claims.Name, Claims.Role);
        PreencherDados(identidade, usuario);

        identidade.SetScopes(pedido.GetScopes());
        // O destinatário vem do cadastro, não do pedido: um site não obtém token de outra API.
        identidade.SetResources(sistema.Api);
        identidade.SetDestinations(Destinos);

        return Results.SignIn(new ClaimsPrincipal(identidade), authenticationScheme: EsquemaOpenId);
    }

    private static async Task<IResult> EmitirTokenAsync(
        HttpContext http, UserManager<Usuario> usuarios, SignInManager<Usuario> sessoes)
    {
        var pedido = ObterPedido(http);

        if (!pedido.IsAuthorizationCodeGrantType() && !pedido.IsRefreshTokenGrantType())
            return Recusar(Errors.UnsupportedGrantType, "Tipo de concessão não suportado.");

        // O OpenIddict já validou o código ou o refresh token; aqui só se confere a conta.
        var resultado = await http.AuthenticateAsync(EsquemaOpenId);
        var id = resultado.Principal?.GetClaim(Claims.Subject);
        var usuario = id is null ? null : await usuarios.FindByIdAsync(id);

        if (usuario is null || !await sessoes.CanSignInAsync(usuario))
            return Recusar(Errors.InvalidGrant, "A conta não pode mais acessar.");

        // Parte das claims originais para manter escopos, destinatário e validade do refresh token.
        var identidade = new ClaimsIdentity(resultado.Principal!.Claims,
            TokenValidationParameters.DefaultAuthenticationType, Claims.Name, Claims.Role);
        PreencherDados(identidade, usuario);
        identidade.SetDestinations(Destinos);

        return Results.SignIn(new ClaimsPrincipal(identidade), authenticationScheme: EsquemaOpenId);
    }

    private static async Task<IResult> SairAsync(
        HttpContext http,
        UserManager<Usuario> usuarios,
        SignInManager<Usuario> sessoes,
        RevogadorDeAcessos revogador)
    {
        // Só encerra sem perguntar quando o pedido traz um id_token emitido por este servidor;
        // assim um link de outro site não desconecta ninguém.
        var dica = await http.AuthenticateAsync(EsquemaOpenId);
        var id = dica.Principal?.GetClaim(Claims.Subject);

        if (id is null)
            return Results.Redirect("/sair");

        await revogador.RevogarTudoAsync(id, http.RequestAborted);

        var sessao = await http.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        if (sessao.Succeeded && usuarios.GetUserId(sessao.Principal) == id)
            await sessoes.SignOutAsync();

        // O OpenIddict redireciona para o post_logout_redirect_uri já validado.
        return Results.SignOut(new AuthenticationProperties { RedirectUri = "/" }, [EsquemaOpenId]);
    }

    private static OpenIddictRequest ObterPedido(HttpContext http) =>
        http.GetOpenIddictServerRequest()
        ?? throw new InvalidOperationException("O pedido OpenID Connect não está disponível.");

    private static void PreencherDados(ClaimsIdentity identidade, Usuario usuario)
    {
        identidade.SetClaim(Claims.Subject, usuario.Id)
            .SetClaim(Claims.PreferredUsername, usuario.UserName)
            .SetClaim(Claims.Name, $"{usuario.Nome} {usuario.Sobrenome}")
            .SetClaim(Claims.Email, usuario.Email);
    }

    // O token de acesso não é criptografado: leva só o mínimo.
    private static IEnumerable<string> Destinos(Claim claim) => claim.Type switch
    {
        Claims.Subject or Claims.PreferredUsername or Claims.Role =>
            [Destinations.AccessToken, Destinations.IdentityToken],
        Claims.Name when claim.Subject?.HasScope(Scopes.Profile) == true => [Destinations.IdentityToken],
        Claims.Email when claim.Subject?.HasScope(Scopes.Email) == true => [Destinations.IdentityToken],
        _ => []
    };

    private static IResult Recusar(string erro, string descricao) => Results.Forbid(
        new AuthenticationProperties(new Dictionary<string, string?>
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = erro,
            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = descricao
        }),
        [EsquemaOpenId]);
}
