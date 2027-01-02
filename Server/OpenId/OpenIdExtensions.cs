using Microsoft.AspNetCore.HttpOverrides;
using Persistence.Context;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Server.OpenId;

public static class OpenIdExtensions
{
    public static readonly TimeSpan DuracaoDoTokenDeAcesso = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan DuracaoDoRefreshToken = TimeSpan.FromDays(7);

    private const string ChaveDoProxy = "Proxy:Confiar";

    public static void AdicionarOpenId(this WebApplicationBuilder builder)
    {
        var configuration = builder.Configuration;

        var emissor = configuration["OpenId:Emissor"]
            ?? throw new InvalidOperationException("Configuração 'OpenId:Emissor' ausente.");
        var pasta = configuration[Chaves.ChaveDaPasta]
            ?? Path.Combine(builder.Environment.ContentRootPath, "chaves");

        // O catálogo é lido sob demanda, para que os testes possam sobrepor a configuração.
        builder.Services.AddSingleton(provider =>
            CatalogoDeSistemas.Carregar(provider.GetRequiredService<IConfiguration>()));
        builder.Services.AddHostedService<SincronizadorDeSistemas>();
        builder.Services.AddScoped<RevogadorDeAcessos>();

        builder.Services.AddOpenIddict()
            .AddCore(options => options.UseEntityFrameworkCore().UseDbContext<AuthDbContext>())
            .AddServer(options =>
            {
                options.SetIssuer(new Uri(emissor));

                options.SetAuthorizationEndpointUris(EndpointsOpenId.Autorizacao)
                    .SetTokenEndpointUris(EndpointsOpenId.Token)
                    .SetEndSessionEndpointUris(EndpointsOpenId.Saida)
                    .SetRevocationEndpointUris(EndpointsOpenId.Revogacao);

                options.AllowAuthorizationCodeFlow().RequireProofKeyForCodeExchange();
                options.AllowRefreshTokenFlow();
                options.RegisterScopes(Scopes.Profile, Scopes.Email, Scopes.OfflineAccess);

                options.SetAccessTokenLifetime(DuracaoDoTokenDeAcesso)
                    .SetRefreshTokenLifetime(DuracaoDoRefreshToken)
                    // Os 7 dias contam do login; renovar não estende o prazo.
                    .DisableSlidingRefreshTokenExpiration();

                // As APIs validam só com a chave pública; o token é assinado, não criptografado.
                options.DisableAccessTokenEncryption();
                options.AddSigningKey(Chaves.CarregarOuCriar(pasta, "assinatura"));
                // Protege códigos e refresh tokens, que só o próprio servidor lê.
                options.AddEncryptionKey(Chaves.CarregarOuCriar(pasta, "criptografia"));

                options.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough()
                    .EnableEndSessionEndpointPassthrough();
            });
    }

    /// <summary>
    /// Aceita os cabeçalhos do Caddy. Só pode ser ligado quando o servidor não tem porta publicada,
    /// como no compose: assim apenas o proxy o alcança.
    /// </summary>
    public static void AdicionarProxyReverso(this WebApplicationBuilder builder) =>
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

    public static void UsarProxyReverso(this WebApplication app)
    {
        if (app.Configuration.GetValue<bool>(ChaveDoProxy))
            app.UseForwardedHeaders();
    }
}
