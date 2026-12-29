using LumiaFoundation.Core.Utils;
using LumiaFoundation.EFRepository.Extensions;
using LumiaFoundation.EFRepository.Utils;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Configuration;
using Persistence.Context;

namespace Persistence.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = new DbConnectionSettings(
            Host: ConfigurationHelper.GetRequired(configuration, VariaveisDoBanco.Host),
            Port: ConfigurationHelper.GetRequired(configuration, VariaveisDoBanco.Porta),
            User: ConfigurationHelper.GetRequired(configuration, VariaveisDoBanco.Usuario),
            Password: ConfigurationHelper.GetRequired(configuration, VariaveisDoBanco.Senha),
            Database: ConfigurationHelper.GetRequired(configuration, VariaveisDoBanco.Banco),
            // O provider do PostgreSQL não usa a versão; os valores acompanham a imagem.
            MajorVersion: 18,
            MinorVersion: 0,
            BuildVersion: 0);

        services.ConfigurePostgreSqlDatabase<AuthDbContext>(
            DbConnectionHelperFactory.BuildDbConnectionHelper(settings), "Persistence");

        return services;
    }
}
