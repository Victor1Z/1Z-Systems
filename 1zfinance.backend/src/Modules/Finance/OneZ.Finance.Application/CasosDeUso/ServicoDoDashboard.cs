using System.Globalization;
using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Application.Tempo;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Repositorios;
using OneZ.SharedKernel.Excecoes;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Finance.Application.CasosDeUso;

/// <summary>
/// Consultas do dashboard: resumo do mês, fluxo de caixa diário e gasto por categoria.
/// </summary>
/// <remarks>
/// Nenhum número daqui é calculado no frontend — <b>D-018</b> vale para o dashboard inteiro, não
/// só para o saldo da conta. O que a tela recebe são valores fechados; somar no cliente
/// produziria total diferente do relatório na primeira transação em aberto.
/// </remarks>
public sealed class ServicoDoDashboard(IConsultasFinanceiras consultas, IRelogio relogio)
{
    public async Task<ResumoMensalResposta> ObterResumoAsync(
        string mesReferencia,
        CancellationToken cancelamento = default)
    {
        var primeiroDia = InterpretarMes(mesReferencia);
        var hoje = relogio.Hoje(FusoDaPlataforma.Padrao);

        var totais = await consultas.ObterTotaisDoMesAsync(primeiroDia, cancelamento);
        var atrasos = await consultas.ObterAtrasosDoMesAsync(primeiroDia, cancelamento);
        var patrimonio = await consultas.ObterPatrimonioAsync(hoje, cancelamento);

        var receitas = totais.FirstOrDefault(item => item.TipoTransacao == TipoTransacao.Receita);
        var despesas = totais.FirstOrDefault(item => item.TipoTransacao == TipoTransacao.Despesa);

        var receitasRealizadas = receitas?.Realizado ?? 0m;
        var despesasRealizadas = despesas?.Realizado ?? 0m;
        var receitasPrevistas = receitas?.Previsto ?? 0m;
        var despesasPrevistas = despesas?.Previsto ?? 0m;

        return new ResumoMensalResposta(
            mesReferencia,
            receitasPrevistas,
            receitasRealizadas,
            despesasPrevistas,
            despesasRealizadas,
            // Realizado e projetado são dois números diferentes e a tela os mostra separados:
            // o primeiro é o que aconteceu, o segundo inclui o que ainda vai acontecer.
            receitasRealizadas - despesasRealizadas,
            receitasPrevistas - despesasPrevistas,
            patrimonio,
            atrasos.QuantidadeAtrasadas,
            atrasos.ValorAtrasado);
    }

    public async Task<IReadOnlyList<PontoFluxoCaixaResposta>> ObterFluxoDeCaixaAsync(
        string mesReferencia,
        CancellationToken cancelamento = default)
    {
        var pontos = await consultas.ObterFluxoDeCaixaAsync(
            InterpretarMes(mesReferencia),
            relogio.Hoje(FusoDaPlataforma.Padrao),
            cancelamento);

        return [.. pontos.Select(PontoFluxoCaixaResposta.De)];
    }

    public async Task<IReadOnlyList<GastoPorCategoriaResposta>> ObterGastosPorCategoriaAsync(
        string mesReferencia,
        CancellationToken cancelamento = default)
    {
        var gastos = await consultas.ObterGastosPorCategoriaAsync(InterpretarMes(mesReferencia), cancelamento);

        var total = gastos.Sum(gasto => gasto.Valor);

        return
        [
            .. gastos
                .Select(gasto => GastoPorCategoriaResposta.De(gasto, total))
                .OrderByDescending(gasto => gasto.Valor)
        ];
    }

    /// <summary>
    /// <c>yyyy-MM</c> — o formato que <c>mesReferenciaAtual()</c> produz no frontend. Aceita
    /// também <c>yyyy-MM-dd</c>, normalizando para o dia 1: os índices de <c>mes_referencia</c>
    /// só protegem porque a data é sempre o primeiro dia do mês.
    /// </summary>
    private static DateOnly InterpretarMes(string mesReferencia)
    {
        if (DateOnly.TryParseExact(mesReferencia, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data))
        {
            return new DateOnly(data.Year, data.Month, 1);
        }

        if (DateOnly.TryParseExact($"{mesReferencia}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var doMes))
        {
            return doMes;
        }

        throw new ExcecaoDeValidacao("mesReferencia", "Informe o mês no formato AAAA-MM.");
    }
}
