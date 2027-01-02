using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Persistence.Entidades;

namespace Persistence.Context;

/// <summary>
/// Banco do servidor de autenticação. Não há roles do Identity: o papel de administrador
/// é por sistema e entra com o cadastro de sistemas.
/// </summary>
public class AuthDbContext(DbContextOptions<AuthDbContext> options) : IdentityUserContext<Usuario>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Tabelas do OpenIddict: sistemas registrados, autorizações e tokens.
        builder.UseOpenIddict();

        builder.Entity<Usuario>(usuario =>
        {
            usuario.Property(u => u.Nome).IsRequired().HasMaxLength(Usuario.TamanhoMaximoDoNome);
            usuario.Property(u => u.Sobrenome).IsRequired().HasMaxLength(Usuario.TamanhoMaximoDoNome);

            // O Identity só confere e-mail repetido na aplicação; o índice único fecha a corrida.
            usuario.HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
        });
    }
}
