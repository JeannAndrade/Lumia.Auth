using Microsoft.AspNetCore.Identity;
using Persistence.Context;
using Persistence.Entidades;
using Server.Contas;

namespace Server.Extensions;

public static class ContasExtensions
{
    public static IServiceCollection AdicionarContas(this IServiceCollection services)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddAuthorization();

        services.AddIdentityCore<Usuario>(options =>
            {
                options.Password.RequiredLength = PoliticaDeConta.TamanhoMinimoDaSenha;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;

                options.User.RequireUniqueEmail = true;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = PoliticaDeConta.TentativasAntesDoBloqueio;
                options.Lockout.DefaultLockoutTimeSpan = PoliticaDeConta.DuracaoDoBloqueio;
            })
            // AspNetUserManager repassa o cancelamento da requisição para as operações no banco.
            .AddUserManager<AspNetUserManager<Usuario>>()
            .AddSignInManager()
            .AddEntityFrameworkStores<AuthDbContext>()
            .AddErrorDescriber<DescritorDeErrosEmPortugues>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "lumia.auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.LoginPath = "/entrar";
            options.LogoutPath = "/sair";
            options.AccessDeniedPath = "/entrar";
            options.ExpireTimeSpan = PoliticaDeConta.InatividadeMaximaDaSessao;
            options.SlidingExpiration = true;
        });

        return services;
    }
}
