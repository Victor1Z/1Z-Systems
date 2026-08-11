using OneZ.Carteira.Application.Contratos;
using OneZ.Carteira.Domain.Consultas;
using OneZ.Carteira.Domain.Cotacoes;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Enums;
using OneZ.Carteira.Domain.Repositorios;
using OneZ.Carteira.Domain.Servicos;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Carteira.Application.CasosDeUso;

/// <summary>
/// Consolidado da carteira: patrimônio, posições, alocação e evolução.
/// </summary>
/// <remarks>
/// Este serviço <b>orquestra</b> e não calcula: busca o histórico, busca os preços e entrega os
/// dois à <see cref="CalculadoraDePosicao"/>, que é pura. A conta de preço médio não depende de
/// banco nem de HTTP, e mantê-la fora daqui é o que permite testá-la com uma lista literal de
/// movimentações.
///
/// Todo o consolidado sai de <b>uma</b> leitura do histórico e <b>uma</b> consulta de cotações em
/// lote. Uma carteira de trinta papéis abre o dashboard com duas idas ao banco e, no pior caso,
/// três chamadas HTTP — não com trinta.
/// </remarks>
public sealed class ServicoDoDashboardDaCarteira(
    IRepositorioDeCarteiras carteiras,
    IRepositorioDeMovimentacoes movimentacoes,
    IRepositorioDeAtivos ativos,
    IConsultaDeCotacoes cotacoes,
    SeletorDeCarteira seletor)
{
    public async Task<ResumoDaCarteiraResposta> ObterResumoAsync(
        Guid? carteiraId,
        CancellationToken cancelamento = default)
    {
        var id = await seletor.ResolverAsync(carteiraId, cancelamento);

        var carteira = await carteiras.ObterComAlocacoesAsync(id, cancelamento)
            ?? throw ExcecaoDeRecursoNaoEncontrado.De("Carteira");

        var historico = await movimentacoes.ListarDaCarteiraAsync(id, cancelamento);
        var papeis = await ativos.ListarDaCarteiraAsync(id, cancelamento);

        var precos = await ConsultarPrecosAsync(papeis, cancelamento);

        var porAtivo = historico
            .GroupBy(movimentacao => movimentacao.AtivoId)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.ToList());

        var posicoes = papeis
            .Select(ativo => CalculadoraDePosicao.Calcular(
                ativo,
                porAtivo.GetValueOrDefault(ativo.Id, []),
                precos.GetValueOrDefault(ativo.Codigo)))
            .ToList();

        var resumo = CalculadoraDePosicao.Consolidar(carteira, posicoes, [.. carteira.AlocacoesIdeais]);

        return ResumoDaCarteiraResposta.De(resumo);
    }

    /// <summary>
    /// Curva de custo investido (C-03). Não é patrimônio a mercado — ver
    /// <see cref="PontoDeEvolucao"/>.
    /// </summary>
    public async Task<IReadOnlyList<PontoDeEvolucaoResposta>> ObterEvolucaoAsync(
        Guid? carteiraId,
        PeriodoDoDashboard periodo,
        CancellationToken cancelamento = default)
    {
        var id = await seletor.ResolverAsync(carteiraId, cancelamento);

        var historico = await movimentacoes.ListarDaCarteiraAsync(id, cancelamento);

        var pontos = CalculadoraDePosicao.CalcularEvolucao(historico, periodo.Desde, periodo.Ate);

        return [.. pontos.Select(PontoDeEvolucaoResposta.De)];
    }

    /// <summary>Detalhe de um papel: a mesma posição da lista, isolada, com o histórico à parte.</summary>
    public async Task<PosicaoResposta> ObterPosicaoAsync(Guid ativoId, CancellationToken cancelamento = default)
    {
        var ativo = await ativos.ObterAsync(ativoId, cancelamento)
            ?? throw ExcecaoDeRecursoNaoEncontrado.De("Ativo");

        var historico = await movimentacoes.ListarDoAtivoAsync(ativoId, cancelamento);
        var precos = await ConsultarPrecosAsync([ativo], cancelamento);

        var posicao = CalculadoraDePosicao.Calcular(ativo, historico, precos.GetValueOrDefault(ativo.Codigo));

        return PosicaoResposta.De(posicao);
    }

    private async Task<IReadOnlyDictionary<string, Cotacao>> ConsultarPrecosAsync(
        IReadOnlyCollection<Ativo> papeis,
        CancellationToken cancelamento)
    {
        if (papeis.Count == 0)
        {
            return new Dictionary<string, Cotacao>(StringComparer.OrdinalIgnoreCase);
        }

        IReadOnlyCollection<(string, TipoAtivo)> chaves =
            [.. papeis.Select(ativo => (ativo.Codigo, ativo.TipoAtivo))];

        return await cotacoes.ObterAsync(chaves, cancelamento);
    }
}
