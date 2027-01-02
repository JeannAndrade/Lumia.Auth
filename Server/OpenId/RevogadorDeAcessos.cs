using LumiaFoundation.Logger.Contracts;
using OpenIddict.Abstractions;

namespace Server.OpenId;

/// <summary>Revoga as autorizações e os tokens de um usuário em todos os sistemas.</summary>
public sealed class RevogadorDeAcessos(
    IOpenIddictAuthorizationManager autorizacoes,
    IOpenIddictTokenManager tokens,
    ILoggerManager logger)
{
    public async Task RevogarTudoAsync(string usuarioId, CancellationToken cancellationToken)
    {
        await autorizacoes.RevokeBySubjectAsync(usuarioId, cancellationToken);
        var revogados = await tokens.RevokeBySubjectAsync(usuarioId, cancellationToken);

        logger.LogInfo($"Acessos da conta {usuarioId} revogados. Tokens: {revogados}.");
    }
}
