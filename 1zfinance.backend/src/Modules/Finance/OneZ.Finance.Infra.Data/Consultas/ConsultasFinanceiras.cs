using Microsoft.EntityFrameworkCore;
using OneZ.Finance.Domain.Consultas;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Repositorios;
using OneZ.Finance.Infra.Data.Persistencia;

namespace OneZ.Finance.Infra.Data.Consultas;

/// <summary>
/// Consultas agregadas do Finance. Toda soma de dinheiro do sistema acontece aqui, em SQL.
/// </summary>
/// <remarks>
/// <b>Duas regras estruturam este arquivo inteiro:</b>
///
/// <list type="number">
///   <item><b>D-018</b> — saldo não é coluna. Cada número sai de <c>saldo_inicial</c> mais as
///   movimentações; persistir o total dessincronizaria no primeiro lançamento retroativo.</item>
///   <item><b>D-011/D-017</b> — transferência é par de linhas e não é receita nem despesa. Ela
///   <b>entra</b> no saldo da conta (o dinheiro se moveu) e <b>sai</b> de todo relatório de
///   resultado (contá-la duplicaria valores).</item>
/// </list>
///
/// A data que delimita cada consulta muda conforme a pergunta, e isso é <b>D-012</b> aplicado:
/// saldo usa <c>data_liquidacao</c> (quando o dinheiro se moveu), resumo do mês usa
/// <c>data_competencia</c> (a que período pertence) e fluxo de caixa usa liquidação para o
/// passado e vencimento para o futuro.
/// </remarks>
public sealed class ConsultasFinanceiras(FinanceDbContext contexto) : IConsultasFinanceiras
{
    private static readonly StatusTransacao[] Liquidados =
        [StatusTransacao.Paga, StatusTransacao.Recebida];

    private static readonly StatusTransacao[] EmAberto =
        [StatusTransacao.Prevista, StatusTransacao.Pendente, StatusTransacao.Atrasada];

    public async Task<SaldoCalculado?> ObterSaldoDaContaAsync(
        Guid contaId,
        DateOnly dataReferencia,
        CancellationToken cancelamento = default)
    {
        var conta = await contexto.Contas
            .Where(conta => conta.Id == contaId)
            .Select(conta => new { conta.Id, conta.SaldoInicial, conta.DataSaldoInicial })
            .FirstOrDefaultAsync(cancelamento);

        if (conta is null)
        {
            return null;
        }

        var liquidados = await contexto.Transacoes
            .Where(transacao => transacao.ContaId == contaId)
            .Where(transacao => Liquidados.Contains(transacao.Status))
            .Where(transacao => transacao.DataLiquidacao >= conta.DataSaldoInicial)
            .Where(transacao => transacao.DataLiquidacao <= dataReferencia)
            .GroupBy(transacao => transacao.TipoTransacao)
            .Select(grupo => new { Tipo = grupo.Key, Total = grupo.Sum(transacao => transacao.ValorEfetivo ?? 0m) })
            .ToListAsync(cancelamento);

        var saldoAtual = conta.SaldoInicial + liquidados.Sum(linha => Sinal(linha.Tipo) * linha.Total);

        // Projeção até o fim do mês da referência: é o horizonte que a tela de contas compara
        // com o saldo atual ("onde esta conta chega no fim do mês"). Ir além transformaria o
        // número em previsão de longo prazo, que é outra pergunta.
        var fimDaProjecao = PrimeiroDiaDoMes(dataReferencia).AddMonths(1).AddDays(-1);

        var abertos = await contexto.Transacoes
            .Where(transacao => transacao.ContaId == contaId)
            .Where(transacao => EmAberto.Contains(transacao.Status))
            .Where(transacao => transacao.DataVencimento <= fimDaProjecao)
            .GroupBy(transacao => transacao.TipoTransacao)
            .Select(grupo => new { Tipo = grupo.Key, Total = grupo.Sum(transacao => transacao.ValorPrevisto) })
            .ToListAsync(cancelamento);

        var saldoProjetado = saldoAtual + abertos.Sum(linha => Sinal(linha.Tipo) * linha.Total);

        return new SaldoCalculado(contaId, saldoAtual, saldoProjetado, dataReferencia);
    }

    /// <summary>
    /// Patrimônio numa consulta só, com <c>join</c> em <c>conta</c>: o corte de
    /// <c>data_saldo_inicial</c> é por conta, então iterar contas em C# viraria N+1.
    /// </summary>
    public async Task<decimal> ObterPatrimonioAsync(
        DateOnly dataReferencia,
        CancellationToken cancelamento = default)
    {
        var saldosIniciais = await contexto.Contas
            .Where(conta => conta.ConsiderarNoPatrimonio)
            .SumAsync(conta => conta.SaldoInicial, cancelamento);

        var movimentos = await (
                from transacao in contexto.Transacoes
                join conta in contexto.Contas on transacao.ContaId equals conta.Id
                where conta.ConsiderarNoPatrimonio
                    && Liquidados.Contains(transacao.Status)
                    && transacao.DataLiquidacao >= conta.DataSaldoInicial
                    && transacao.DataLiquidacao <= dataReferencia
                group transacao by transacao.TipoTransacao into grupo
                select new { Tipo = grupo.Key, Total = grupo.Sum(transacao => transacao.ValorEfetivo ?? 0m) })
            .ToListAsync(cancelamento);

        return saldosIniciais + movimentos.Sum(linha => Sinal(linha.Tipo) * linha.Total);
    }

    /// <summary>
    /// Receitas e despesas do mês por <b>competência</b> — a energia de julho paga em agosto
    /// pertence a julho (D-012). É o que separa "resumo do mês" de "o que vence este mês".
    /// </summary>
    public async Task<IReadOnlyList<TotaisPorTipo>> ObterTotaisDoMesAsync(
        DateOnly primeiroDiaDoMes,
        CancellationToken cancelamento = default)
    {
        var ultimoDia = primeiroDiaDoMes.AddMonths(1).AddDays(-1);

        var linhas = await DoResultado(primeiroDiaDoMes, ultimoDia)
            .GroupBy(transacao => transacao.TipoTransacao)
            .Select(grupo => new
            {
                Tipo = grupo.Key,
                Realizado = grupo.Sum(transacao =>
                    Liquidados.Contains(transacao.Status) ? transacao.ValorEfetivo ?? 0m : 0m),
                // Previsto é o total do mês: o já liquidado pelo valor real, o resto pela estimativa.
                Previsto = grupo.Sum(transacao => transacao.ValorEfetivo ?? transacao.ValorPrevisto),
            })
            .ToListAsync(cancelamento);

        return [.. linhas.Select(linha => new TotaisPorTipo(linha.Tipo, linha.Realizado, linha.Previsto))];
    }

    public async Task<AtrasosDoMes> ObterAtrasosDoMesAsync(
        DateOnly primeiroDiaDoMes,
        CancellationToken cancelamento = default)
    {
        var ultimoDia = primeiroDiaDoMes.AddMonths(1).AddDays(-1);

        // Atraso é medido por vencimento, não por competência: o que caracteriza o atraso é a
        // data em que deveria ter sido pago.
        var atrasadas = contexto.Transacoes
            .Where(transacao => transacao.Status == StatusTransacao.Atrasada)
            .Where(transacao => transacao.DataVencimento >= primeiroDiaDoMes)
            .Where(transacao => transacao.DataVencimento <= ultimoDia);

        var quantidade = await atrasadas.CountAsync(cancelamento);
        var valor = await atrasadas.SumAsync(transacao => transacao.ValorPrevisto, cancelamento);

        return new AtrasosDoMes(quantidade, valor);
    }

    /// <summary>
    /// Um ponto por dia do mês. O acumulado parte do saldo <b>real</b> de todas as contas na
    /// véspera do dia 1, e não de zero — um gráfico que começa em zero mostra a forma certa com
    /// os números errados.
    /// </summary>
    public async Task<IReadOnlyList<PontoDeFluxo>> ObterFluxoDeCaixaAsync(
        DateOnly primeiroDiaDoMes,
        DateOnly hoje,
        CancellationToken cancelamento = default)
    {
        var ultimoDia = primeiroDiaDoMes.AddMonths(1).AddDays(-1);

        var acumulado = await ObterSaldoDeTodasAsContasAsync(primeiroDiaDoMes.AddDays(-1), cancelamento);

        // Conta cuja data de saldo inicial cai <b>dentro</b> do mês só passa a existir a partir
        // dela — caso normal no primeiro mês de uso. Sem isto o gráfico começaria em zero e o
        // saldo inicial da conta nunca entraria: o corte da véspera do dia 1 o deixaria de fora.
        var saldosIniciaisNoMes = (await contexto.Contas
                .Where(conta => conta.DataSaldoInicial >= primeiroDiaDoMes)
                .Where(conta => conta.DataSaldoInicial <= ultimoDia)
                .GroupBy(conta => conta.DataSaldoInicial)
                .Select(grupo => new { Data = grupo.Key, Total = grupo.Sum(conta => conta.SaldoInicial) })
                .ToListAsync(cancelamento))
            .ToDictionary(linha => linha.Data, linha => linha.Total);

        // Dia a dia, o que de fato movimentou (liquidação) para o passado e o que deve
        // movimentar (vencimento) para o futuro. São as duas metades do mesmo gráfico.
        var realizados = await contexto.Transacoes
            .Where(transacao => transacao.ContaId != null)
            .Where(transacao => Liquidados.Contains(transacao.Status))
            .Where(transacao => transacao.DataLiquidacao >= primeiroDiaDoMes)
            .Where(transacao => transacao.DataLiquidacao <= ultimoDia)
            .GroupBy(transacao => new { Data = transacao.DataLiquidacao!.Value, transacao.TipoTransacao })
            .Select(grupo => new
            {
                grupo.Key.Data,
                grupo.Key.TipoTransacao,
                Total = grupo.Sum(transacao => transacao.ValorEfetivo ?? 0m),
            })
            .ToListAsync(cancelamento);

        var previstos = await contexto.Transacoes
            .Where(transacao => transacao.ContaId != null)
            .Where(transacao => EmAberto.Contains(transacao.Status))
            .Where(transacao => transacao.DataVencimento >= primeiroDiaDoMes)
            .Where(transacao => transacao.DataVencimento <= ultimoDia)
            .GroupBy(transacao => new { Data = transacao.DataVencimento, transacao.TipoTransacao })
            .Select(grupo => new
            {
                grupo.Key.Data,
                grupo.Key.TipoTransacao,
                Total = grupo.Sum(transacao => transacao.ValorPrevisto),
            })
            .ToListAsync(cancelamento);

        var porDia = realizados
            .Concat(previstos)
            .GroupBy(linha => linha.Data)
            .ToDictionary(
                grupo => grupo.Key,
                grupo => (
                    Entradas: grupo.Where(linha => Sinal(linha.TipoTransacao) > 0).Sum(linha => linha.Total),
                    Saidas: grupo.Where(linha => Sinal(linha.TipoTransacao) < 0).Sum(linha => linha.Total)));

        var pontos = new List<PontoDeFluxo>();

        for (var data = primeiroDiaDoMes; data <= ultimoDia; data = data.AddDays(1))
        {
            var (entradas, saidas) = porDia.GetValueOrDefault(data, (0m, 0m));

            // Saldo inicial entra no acumulado, não em `entradas`: é o ponto de partida da conta,
            // não dinheiro que se movimentou naquele dia.
            acumulado += saldosIniciaisNoMes.GetValueOrDefault(data, 0m) + entradas - saidas;

            pontos.Add(new PontoDeFluxo(data, entradas, saidas, acumulado, Projetado: data > hoje));
        }

        return pontos;
    }

    /// <summary>
    /// Despesas do mês por categoria, por competência. Inclui previsto e pendente de propósito:
    /// a pergunta da tela é "para onde vai o dinheiro deste mês", e esperar a liquidação deixaria
    /// o gráfico vazio no dia 1.
    /// </summary>
    public async Task<IReadOnlyList<GastoDeCategoria>> ObterGastosPorCategoriaAsync(
        DateOnly primeiroDiaDoMes,
        CancellationToken cancelamento = default)
    {
        var ultimoDia = primeiroDiaDoMes.AddMonths(1).AddDays(-1);

        var linhas = await DoResultado(primeiroDiaDoMes, ultimoDia)
            .Where(transacao => transacao.TipoTransacao == TipoTransacao.Despesa)
            .GroupBy(transacao => new
            {
                transacao.CategoriaId,
                Nome = transacao.Categoria != null ? transacao.Categoria.Nome : null,
                Cor = transacao.Categoria != null ? transacao.Categoria.Cor : null,
            })
            .Select(grupo => new
            {
                grupo.Key.CategoriaId,
                grupo.Key.Nome,
                grupo.Key.Cor,
                Total = grupo.Sum(transacao => transacao.ValorEfetivo ?? transacao.ValorPrevisto),
            })
            .ToListAsync(cancelamento);

        return
        [
            .. linhas
                .Select(linha => new GastoDeCategoria(linha.CategoriaId, linha.Nome, linha.Cor, linha.Total))
                .OrderByDescending(gasto => gasto.Valor)
        ];
    }

    /// <summary>
    /// Base dos relatórios de resultado: receita e despesa do período por competência, sem
    /// canceladas e <b>sem as duas pontas de transferência</b> (D-011).
    /// </summary>
    private IQueryable<Transacao> DoResultado(DateOnly inicio, DateOnly fim) =>
        contexto.Transacoes
            .Where(transacao => transacao.Status != StatusTransacao.Cancelada)
            .Where(transacao =>
                transacao.TipoTransacao == TipoTransacao.Receita
                || transacao.TipoTransacao == TipoTransacao.Despesa)
            .Where(transacao => transacao.DataCompetencia >= inicio)
            .Where(transacao => transacao.DataCompetencia <= fim);

    /// <summary>Saldo realizado de todas as contas numa data — o ponto de partida do fluxo de caixa.</summary>
    private async Task<decimal> ObterSaldoDeTodasAsContasAsync(DateOnly dataReferencia, CancellationToken cancelamento)
    {
        var saldosIniciais = await contexto.Contas
            .Where(conta => conta.DataSaldoInicial <= dataReferencia)
            .SumAsync(conta => conta.SaldoInicial, cancelamento);

        var movimentos = await (
                from transacao in contexto.Transacoes
                join conta in contexto.Contas on transacao.ContaId equals conta.Id
                where Liquidados.Contains(transacao.Status)
                    && transacao.DataLiquidacao >= conta.DataSaldoInicial
                    && transacao.DataLiquidacao <= dataReferencia
                group transacao by transacao.TipoTransacao into grupo
                select new { Tipo = grupo.Key, Total = grupo.Sum(transacao => transacao.ValorEfetivo ?? 0m) })
            .ToListAsync(cancelamento);

        return saldosIniciais + movimentos.Sum(linha => Sinal(linha.Tipo) * linha.Total);
    }

    /// <summary>
    /// Sinal do movimento no saldo. Espelha <c>Transacao.Sinal</c>, que é propriedade calculada e
    /// por isso não é traduzível para SQL — a soma vem agrupada por tipo justamente para o sinal
    /// ser aplicado aqui, sobre quatro linhas, e não sobre milhares.
    /// </summary>
    private static int Sinal(TipoTransacao tipo) => tipo switch
    {
        TipoTransacao.Receita or TipoTransacao.TransferenciaEntrada => 1,
        _ => -1,
    };

    private static DateOnly PrimeiroDiaDoMes(DateOnly data) => new(data.Year, data.Month, 1);
}
