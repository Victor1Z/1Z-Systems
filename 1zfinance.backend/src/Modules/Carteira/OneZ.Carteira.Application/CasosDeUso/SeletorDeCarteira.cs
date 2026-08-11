using OneZ.Carteira.Domain.Repositorios;
using OneZ.SharedKernel.Excecoes;
using OneZ.SharedKernel.Preferencias;

namespace OneZ.Carteira.Application.CasosDeUso;

/// <summary>
/// Resolve qual carteira está selecionada. Todo caso de uso do módulo passa por aqui quando a
/// requisição não nomeia uma carteira explicitamente.
/// </summary>
/// <remarks>
/// A seleção vive em <c>core.preferencia_usuario</c> (C-06), alcançada pelo contrato publicado
/// <see cref="IPreferenciasDoUsuario"/> — o módulo não conhece a tabela do núcleo.
///
/// A resolução é <b>tolerante</b> de propósito: preferência apontando para carteira apagada, ou
/// usuário que nunca escolheu nenhuma, caem na primeira carteira ativa em vez de virar erro.
/// Um 404 ao abrir o dashboard porque a preferência ficou obsoleta seria um beco sem saída — a
/// tela não teria como se recuperar sozinha.
/// </remarks>
public sealed class SeletorDeCarteira(
    IRepositorioDeCarteiras carteiras,
    IPreferenciasDoUsuario preferencias)
{
    /// <summary>Convenção de chave do núcleo: <c>&lt;modulo&gt;.&lt;chave&gt;</c>.</summary>
    public const string ChaveDePreferencia = "carteira.carteiraSelecionada";

    /// <summary>Id da carteira selecionada, ou nulo quando o usuário ainda não tem nenhuma carteira.</summary>
    public async Task<Guid?> ObterSelecionadaAsync(CancellationToken cancelamento = default)
    {
        var salva = await preferencias.ObterAsync(ChaveDePreferencia, cancelamento);

        if (Guid.TryParse(salva, out var id) && await carteiras.ExisteAsync(id, cancelamento))
        {
            return id;
        }

        var disponiveis = await carteiras.ListarAsync(cancelamento);

        // Ordenada com as ativas primeiro pelo repositório: quem tem uma carteira encerrada e uma
        // em uso cai na que está em uso.
        return disponiveis.Count == 0 ? null : disponiveis[0].Id;
    }

    /// <summary>Igual a <see cref="ObterSelecionadaAsync"/>, mas falha em vez de devolver nulo.</summary>
    public async Task<Guid> ExigirSelecionadaAsync(CancellationToken cancelamento = default) =>
        await ObterSelecionadaAsync(cancelamento)
        ?? throw new ExcecaoDeDominio(
            "Nenhuma carteira cadastrada. Crie uma carteira antes de lançar movimentações.");

    /// <summary>
    /// Resolve o id efetivo: o informado na requisição, se houver, senão o selecionado. É o que
    /// permite a mesma rota servir tanto o dashboard da carteira ativa quanto uma consulta
    /// dirigida a outra carteira.
    /// </summary>
    public async Task<Guid> ResolverAsync(Guid? carteiraId, CancellationToken cancelamento = default) =>
        carteiraId ?? await ExigirSelecionadaAsync(cancelamento);

    public Task SelecionarAsync(Guid carteiraId, CancellationToken cancelamento = default) =>
        preferencias.DefinirAsync(ChaveDePreferencia, carteiraId.ToString(), cancelamento);

    public Task LimparSelecaoAsync(CancellationToken cancelamento = default) =>
        preferencias.DefinirAsync(ChaveDePreferencia, null, cancelamento);
}
