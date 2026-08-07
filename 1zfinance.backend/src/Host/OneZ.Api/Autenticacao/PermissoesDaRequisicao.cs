using OneZ.Core.Application.Abstracoes;

namespace OneZ.Api.Autenticacao;

/// <inheritdoc cref="IPermissoesDoUsuario"/>
/// <remarks>
/// Lê as claims que <see cref="ClientRolesDoToken"/> achatou na validação do token. Fora de uma
/// requisição HTTP devolve vazio.
/// </remarks>
public sealed class PermissoesDaRequisicao(IHttpContextAccessor acessor) : IPermissoesDoUsuario
{
    public IReadOnlyCollection<string> Codigos =>
        acessor.HttpContext?.User
            .FindAll(ClientRolesDoToken.TipoDeClaim)
            .Select(claim => claim.Value)
            .ToArray()
        ?? [];
}
