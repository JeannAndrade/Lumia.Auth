using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Context;
using Persistence.Extensions;

namespace Persistence.ContextFactory;

/// <summary>Usada pelo <c>dotnet ef</c> e pelo migration bundle. Lê as variáveis de ambiente.</summary>
public class AuthDbContextFactory : IDesignTimeDbContextFactory<AuthDbContext>
{
    public AuthDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddEnvironmentVariables()
            .Build();

        var services = new ServiceCollection();
        services.AddPersistence(configuration);

        return services.BuildServiceProvider().GetRequiredService<AuthDbContext>();
    }
}
