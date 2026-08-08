using OneZ.Core.Application.Abstracoes;

namespace OneZ.Api.Autenticacao;

/// <inheritdoc cref="IPerfisDoUsuario"/>
/// <remarks>
/// Lê as claims que <see cref="PerfisDoToken"/> achatou na validação do token. Fora de uma
/// requisição HTTP devolve vazio.
/// </remarks>
public sealed class PerfisDaRequisicao(IHttpContextAccessor acessor) : IPerfisDoUsuario
{
    public IReadOnlyCollection<string> Perfis =>
        acessor.HttpContext?.User
            .FindAll(PerfisDoToken.TipoDeClaim)
            .Select(claim => claim.Value)
            .ToArray()
        ?? [];
}
