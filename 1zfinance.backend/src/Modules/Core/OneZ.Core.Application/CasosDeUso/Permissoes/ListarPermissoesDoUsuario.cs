using OneZ.Core.Application.Abstracoes;
using OneZ.Core.Domain.Repositorios;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;
using OneZ.SharedKernel.Modulos;

namespace OneZ.Core.Application.CasosDeUso.Permissoes;

/// <summary>
/// <c>GET /api/v1/core/permissoes</c> — códigos <c>&lt;modulo&gt;.&lt;entidade&gt;.&lt;acao&gt;</c>
/// que o usuário possui. O frontend usa a lista para esconder botões
/// (<c>usar-permissoes.ts</c>); autorizar de verdade é papel de cada endpoint.
/// </summary>
/// <remarks>
/// <b>A concessão mudou de lugar, a regra não.</b> Antes o cruzamento era
/// <c>usuario_papel × papel_permissao</c> no banco; agora a concessão vem nas <i>client roles</i>
/// do token do Keycloak. O contrato HTTP é o mesmo, e o frontend não percebeu a troca.
///
/// O resultado é a interseção de três coisas:
/// <list type="number">
///   <item>o que o realm concedeu ao usuário (roles do token);</item>
///   <item>o que os módulos declaram existir (<see cref="IModuloDaPlataforma.Permissoes"/>) — é o
///   que descarta roles de clients que não são módulos, como <c>account.manage-account</c>;</item>
///   <item>quais módulos o usuário mantém <b>ativos</b> — módulo desligado não entrega permissão,
///   senão o menu de um módulo desativado voltaria a aparecer.</item>
/// </list>
/// </remarks>
public sealed class ListarPermissoesDoUsuario(
    IRepositorioDeModulos modulos,
    IEnumerable<IModuloDaPlataforma> modulosDaPlataforma,
    IPermissoesDoUsuario permissoesDoToken,
    IUsuarioAtual usuarioAtual)
{
    public async Task<IReadOnlyList<string>> ExecutarAsync(CancellationToken cancelamento = default)
    {
        var usuarioId = usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");

        var concedidas = permissoesDoToken.Codigos;

        if (concedidas.Count == 0)
        {
            return [];
        }

        var catalogo = await modulos.ListarParaUsuarioAsync(usuarioId, cancelamento);

        var codigosAtivos = catalogo
            .Where(item => item.Vinculo?.Ativo == true)
            .Select(item => item.Modulo.Codigo)
            .ToHashSet();

        if (codigosAtivos.Count == 0)
        {
            return [];
        }

        var declaradas = modulosDaPlataforma
            .Where(modulo => codigosAtivos.Contains(modulo.Codigo))
            .SelectMany(modulo => modulo.Permissoes)
            .ToHashSet();

        return [.. concedidas.Where(declaradas.Contains).Order()];
    }
}
