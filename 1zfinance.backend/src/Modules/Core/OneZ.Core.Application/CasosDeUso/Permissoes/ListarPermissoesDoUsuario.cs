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
/// <b>A concessão mudou de granularidade, o contrato não.</b> O token não traz mais uma role por
/// funcionalidade: traz o <b>perfil</b> do usuário (<c>acesso-basico</c>). Quem sabe traduzir
/// perfil em funcionalidade é o catálogo de cada módulo. A resposta HTTP continua sendo a mesma
/// lista de códigos, e o frontend não percebeu a troca.
///
/// O resultado é a interseção de três coisas:
/// <list type="number">
///   <item>quais módulos o usuário mantém <b>ativos</b> — módulo desligado não entrega
///   funcionalidade, senão o menu de um módulo desativado voltaria a aparecer;</item>
///   <item>o que esses módulos declaram existir (<see cref="IModuloDaPlataforma.Permissoes"/>);</item>
///   <item>quais dessas funcionalidades caem num perfil que o realm concedeu ao usuário.</item>
/// </list>
///
/// Perfil que o token traz e nenhum módulo reconhece (<c>offline_access</c> e as demais roles
/// embutidas do Keycloak) não abre nada — a lista é construída a partir do catálogo, nunca a
/// partir do token.
/// </remarks>
public sealed class ListarPermissoesDoUsuario(
    IRepositorioDeModulos modulos,
    IEnumerable<IModuloDaPlataforma> modulosDaPlataforma,
    IPerfisDoUsuario perfisDoToken,
    IUsuarioAtual usuarioAtual)
{
    public async Task<IReadOnlyList<string>> ExecutarAsync(CancellationToken cancelamento = default)
    {
        var usuarioId = usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");

        var perfis = perfisDoToken.Perfis.ToHashSet();

        if (perfis.Count == 0)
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

        return
        [
            .. modulosDaPlataforma
                .Where(modulo => codigosAtivos.Contains(modulo.Codigo))
                .SelectMany(modulo => modulo.Permissoes)
                .Where(permissao => perfis.Contains(permissao.Perfil))
                .Select(permissao => permissao.Codigo)
                .Distinct()
                .Order(),
        ];
    }
}
