using LumiaFoundation.Logger.Contracts;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Server.OpenId;

/// <summary>Na subida do servidor, faz os clientes registrados no banco espelharem o arquivo.</summary>
public sealed class SincronizadorDeSistemas(
    CatalogoDeSistemas catalogo,
    IServiceScopeFactory escopos,
    ILoggerManager logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!catalogo.Configurado)
            return;

        using var escopo = escopos.CreateScope();
        var aplicacoes = escopo.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();

        foreach (var sistema in catalogo.Todos)
        {
            var existente = await aplicacoes.FindByClientIdAsync(sistema.Id, cancellationToken);

            if (existente is null)
                await aplicacoes.CreateAsync(Descrever(sistema), cancellationToken);
            else
                await aplicacoes.UpdateAsync(existente, Descrever(sistema), cancellationToken);
        }

        var removidos = new List<object>();
        await foreach (var aplicacao in aplicacoes.ListAsync(cancellationToken: cancellationToken))
        {
            if (catalogo.Buscar(await aplicacoes.GetClientIdAsync(aplicacao, cancellationToken)) is null)
                removidos.Add(aplicacao);
        }

        // Excluir o cliente exclui também as autorizações e os tokens dele.
        foreach (var aplicacao in removidos)
            await aplicacoes.DeleteAsync(aplicacao, cancellationToken);

        logger.LogInfo($"Sistemas registrados: {catalogo.Todos.Count}. Removidos: {removidos.Count}.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static OpenIddictApplicationDescriptor Descrever(Sistema sistema)
    {
        var descritor = new OpenIddictApplicationDescriptor
        {
            ClientId = sistema.Id,
            ClientSecret = sistema.Segredo,
            ClientType = ClientTypes.Confidential,
            ConsentType = ConsentTypes.Implicit,
            DisplayName = sistema.Nome,
            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.Endpoints.EndSession,
                Permissions.Endpoints.Revocation,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.RefreshToken,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Profile,
                Permissions.Scopes.Email
            },
            Requirements = { Requirements.Features.ProofKeyForCodeExchange }
        };

        descritor.RedirectUris.UnionWith(sistema.RedirectUris);
        descritor.PostLogoutRedirectUris.UnionWith(sistema.PostLogoutRedirectUris);
        return descritor;
    }
}
