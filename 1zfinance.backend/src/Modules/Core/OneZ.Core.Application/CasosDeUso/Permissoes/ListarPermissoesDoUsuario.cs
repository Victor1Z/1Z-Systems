using OneZ.Core.Domain.Repositorios;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Core.Application.CasosDeUso.Permissoes;

/// <summary>
/// <c>GET /api/v1/core/permissoes</c> — códigos <c>&lt;modulo&gt;.&lt;entidade&gt;.&lt;acao&gt;</c>
/// que o usuário possui. O frontend usa a lista para esconder botões
/// (<c>usar-permissoes.ts</c>); autorizar de verdade é papel de cada endpoint.
/// </summary>
/// <remarks>
/// <b>Regra da v1, deliberada:</b> em uso individual o dono da conta tem todas as permissões
/// dos módulos que ativou — não existe tela para criar papéis ainda, e um papel padrão vazio
/// deixaria a interface toda desabilitada.
///
/// Módulo <b>desativado</b> não entrega permissão: a permissão acompanha o módulo, senão o
/// menu de um módulo desligado voltaria a aparecer. Quando <c>core.papel</c> ganhar tela, este
/// caso de uso passa a intersectar com os papéis do usuário — o contrato HTTP não muda.
/// </remarks>
public sealed class ListarPermissoesDoUsuario(
    IRepositorioDeModulos modulos,
    IUsuarioAtual usuarioAtual)
{
    public async Task<IReadOnlyList<string>> ExecutarAsync(CancellationToken cancelamento = default)
    {
        var usuarioId = usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");

        var catalogo = await modulos.ListarParaUsuarioAsync(usuarioId, cancelamento);

        var codigosAtivos = catalogo
            .Where(item => item.Vinculo?.Ativo == true)
            .Select(item => item.Modulo.Codigo)
            .ToArray();

        if (codigosAtivos.Length == 0)
        {
            return [];
        }

        return await modulos.ListarPermissoesDeAsync(codigosAtivos, cancelamento);
    }
}
