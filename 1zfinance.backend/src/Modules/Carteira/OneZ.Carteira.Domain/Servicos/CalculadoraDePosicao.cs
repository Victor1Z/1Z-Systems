using OneZ.Carteira.Domain.Consultas;
using OneZ.Carteira.Domain.Cotacoes;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Enums;

namespace OneZ.Carteira.Domain.Servicos;

/// <summary>
/// Transforma histórico de movimentações em posição. É o coração do módulo e é <b>puro</b>: sem
/// banco, sem HTTP, sem relógio — entram entidades e cotações, sai o consolidado.
/// </summary>
/// <remarks>
/// Que isto seja função pura não é purismo: preço médio é a conta que o usuário confere na mão e
/// que precisa bater com a corretora. Sendo pura, ela é testável com uma lista literal de
/// movimentações e sem nenhuma infraestrutura de pé.
///
/// <b>Método do custo médio</b>, que é o adotado no Brasil para apuração de custo: a venda baixa
/// o custo pelo preço médio vigente, não pelo preço de venda. É o que faz o preço médio da
/// posição remanescente não se mexer quando parte dela é vendida.
/// </remarks>
public static class CalculadoraDePosicao
{
    /// <summary>Casas usadas em valor monetário — DECIMAL(18,2), como todo dinheiro da plataforma (D-014).</summary>
    private const int CasasMonetarias = 2;

    /// <summary>Casas de quantidade: cripto se compra em frações, e 0,00000001 BTC é posição válida.</summary>
    private const int CasasDeQuantidade = 8;

    /// <summary>Casas de preço médio — mais que dinheiro para o valor não derivar ao multiplicar pela quantidade.</summary>
    private const int CasasDePreco = 6;

    /// <summary>
    /// Consolida um papel. As movimentações <b>precisam</b> vir ordenadas por data: no custo
    /// médio, a ordem dos eventos muda o resultado, porque a baixa de uma venda usa o preço médio
    /// vigente naquele instante e não o preço médio final.
    /// </summary>
    public static PosicaoDoAtivo Calcular(
        Ativo ativo,
        IEnumerable<Movimentacao> movimentacoes,
        Cotacao? cotacao)
    {
        var quantidade = 0m;
        var custo = 0m;
        var totalInvestido = 0m;
        var resultadoRealizado = 0m;
        var proventos = 0m;

        foreach (var movimentacao in movimentacoes.OrderBy(item => item.Data).ThenBy(item => item.Id))
        {
            switch (movimentacao.Tipo)
            {
                case TipoMovimentacao.Compra:
                    quantidade += movimentacao.Quantidade;
                    custo += movimentacao.ValorLiquido;
                    totalInvestido += movimentacao.ValorLiquido;
                    break;

                case TipoMovimentacao.Venda:
                    // Preço médio no momento da venda, não no fim: é ele que define quanto de
                    // custo sai junto com as unidades vendidas.
                    var precoMedioVigente = quantidade > 0 ? custo / quantidade : 0m;
                    var vendida = Math.Min(movimentacao.Quantidade, quantidade);
                    var custoBaixado = precoMedioVigente * vendida;

                    quantidade -= vendida;
                    custo -= custoBaixado;
                    resultadoRealizado += movimentacao.ValorLiquido - custoBaixado;
                    break;

                case TipoMovimentacao.Provento:
                    // Não toca em quantidade nem em custo: é retorno, não aquisição.
                    proventos += movimentacao.ValorBruto;
                    break;
            }
        }

        // Venda total costuma deixar resíduo de centavo no custo por arredondamento de divisão.
        // Zerado explicitamente: posição encerrada com "custo de R$ 0,0000001" apareceria na tela
        // como um ativo fantasma.
        if (quantidade <= 0)
        {
            quantidade = 0m;
            custo = 0m;
        }

        var precoMedio = quantidade > 0 ? custo / quantidade : 0m;
        var precoAtual = cotacao?.Preco;
        var saldoAtual = precoAtual is null ? null : (decimal?)(quantidade * precoAtual.Value);

        var variacao = precoAtual is null || quantidade == 0 ? null : (decimal?)(precoAtual.Value - precoMedio);

        var variacaoPercentual = variacao is null || precoMedio == 0
            ? null
            : (decimal?)(variacao.Value / precoMedio * 100m);

        // Ganho total = o que a posição valorizou + o que já foi realizado em venda + o que caiu
        // na conta como provento. Sobre o total investido, não sobre o custo remanescente: quem
        // vendeu metade da posição continua tendo investido o valor cheio.
        var rentabilidade = totalInvestido <= 0 || saldoAtual is null
            ? null
            : (decimal?)((saldoAtual.Value - custo + resultadoRealizado + proventos) / totalInvestido * 100m);

        return new PosicaoDoAtivo(
            ativo.Id,
            ativo.Codigo,
            ativo.TipoAtivo,
            ativo.Nome ?? cotacao?.Nome,
            Arredondar(quantidade, CasasDeQuantidade),
            Arredondar(precoMedio, CasasDePreco),
            Arredondar(custo, CasasMonetarias),
            Arredondar(totalInvestido, CasasMonetarias),
            Arredondar(resultadoRealizado, CasasMonetarias),
            Arredondar(proventos, CasasMonetarias),
            Arredondar(precoAtual, CasasDePreco),
            Arredondar(saldoAtual, CasasMonetarias),
            Arredondar(variacao, CasasDePreco),
            Arredondar(variacaoPercentual, CasasMonetarias),
            Arredondar(rentabilidade, CasasMonetarias),
            PercentualDaCarteira: null,
            cotacao?.AtualizadoEm);
    }

    /// <summary>
    /// Junta as posições num consolidado de carteira: participação de cada papel, participação de
    /// cada classe e comparação com a meta.
    /// </summary>
    /// <remarks>
    /// Posições zeradas (papel inteiramente vendido) <b>não</b> entram: elas continuam existindo
    /// como histórico, mas somar um ativo com quantidade zero à lista da carteira só faria a tela
    /// crescer sem informar nada. O resultado realizado delas, esse sim, continua contabilizado.
    /// </remarks>
    public static ResumoDaCarteira Consolidar(
        CarteiraDeInvestimentos carteira,
        IReadOnlyList<PosicaoDoAtivo> posicoes,
        IReadOnlyCollection<AlocacaoIdeal> alocacoesIdeais)
    {
        var abertas = posicoes.Where(posicao => posicao.Quantidade > 0).ToList();

        var patrimonio = abertas.Any(posicao => posicao.SaldoAtual is not null)
            ? abertas.Sum(posicao => posicao.SaldoAtual ?? 0m)
            : (decimal?)null;

        var comPercentual = abertas
            .Select(posicao => posicao with
            {
                PercentualDaCarteira = patrimonio is null or 0 || posicao.SaldoAtual is null
                    ? null
                    : Arredondar(posicao.SaldoAtual.Value / patrimonio.Value * 100m, CasasMonetarias),
            })
            .OrderByDescending(posicao => posicao.SaldoAtual ?? 0m)
            .ThenBy(posicao => posicao.Codigo)
            .ToList();

        var custoTotal = abertas.Sum(posicao => posicao.CustoTotal);
        var totalInvestido = posicoes.Sum(posicao => posicao.TotalInvestido);
        var resultadoRealizado = posicoes.Sum(posicao => posicao.ResultadoRealizado);
        var proventos = posicoes.Sum(posicao => posicao.ProventosRecebidos);

        var rentabilidade = totalInvestido <= 0 || patrimonio is null
            ? null
            : (decimal?)((patrimonio.Value - custoTotal + resultadoRealizado + proventos) / totalInvestido * 100m);

        return new ResumoDaCarteira(
            carteira.Id,
            carteira.Nome,
            Arredondar(patrimonio, CasasMonetarias),
            Arredondar(custoTotal, CasasMonetarias),
            Arredondar(totalInvestido, CasasMonetarias),
            Arredondar(resultadoRealizado, CasasMonetarias),
            Arredondar(proventos, CasasMonetarias),
            Arredondar(rentabilidade, CasasMonetarias),
            comPercentual.Count,
            comPercentual.Count(posicao => posicao.PrecoAtual is null),
            comPercentual,
            MontarAlocacoes(comPercentual, alocacoesIdeais, patrimonio));
    }

    /// <summary>
    /// Confronta participação real e meta por classe (C-04). Aparecem na lista tanto as classes
    /// que a carteira tem quanto as que só existem como meta — uma meta de 30% em renda fixa numa
    /// carteira sem renda fixa nenhuma é justamente o caso em que o indicador precisa aparecer.
    /// </summary>
    private static IReadOnlyList<AlocacaoDaClasse> MontarAlocacoes(
        IReadOnlyList<PosicaoDoAtivo> posicoes,
        IReadOnlyCollection<AlocacaoIdeal> alocacoesIdeais,
        decimal? patrimonio)
    {
        var metas = alocacoesIdeais.ToDictionary(meta => meta.TipoAtivo, meta => meta.PercentualIdeal);

        var saldosPorTipo = posicoes
            .GroupBy(posicao => posicao.TipoAtivo)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.Sum(posicao => posicao.SaldoAtual ?? 0m));

        var tipos = saldosPorTipo.Keys.Union(metas.Keys).OrderBy(tipo => tipo.ToString());

        var alocacoes = new List<AlocacaoDaClasse>();

        foreach (var tipo in tipos)
        {
            var saldo = saldosPorTipo.GetValueOrDefault(tipo);

            var percentualAtual = patrimonio is null or 0
                ? null
                : (decimal?)(saldo / patrimonio.Value * 100m);

            var percentualIdeal = metas.TryGetValue(tipo, out var meta) ? meta : (decimal?)null;

            var comprar = percentualIdeal is not null
                && percentualAtual is not null
                && percentualAtual.Value < percentualIdeal.Value;

            var valorParaMeta = comprar && patrimonio is not null
                ? (decimal?)(percentualIdeal!.Value / 100m * patrimonio.Value - saldo)
                : null;

            alocacoes.Add(new AlocacaoDaClasse(
                tipo,
                Arredondar(saldo, CasasMonetarias),
                Arredondar(percentualAtual, CasasMonetarias),
                percentualIdeal,
                comprar,
                Arredondar(valorParaMeta, CasasMonetarias)));
        }

        return alocacoes;
    }

    /// <summary>
    /// Curva de custo investido ao longo do tempo (C-03) — um ponto por dia em que houve
    /// movimentação, com o custo acumulado da carteira <b>depois</b> daquele dia.
    /// </summary>
    /// <remarks>
    /// Não é marcação a mercado: o valor de cada ponto é o que estava investido, não o que a
    /// carteira valia. Reconstruir o segundo exigiria preço histórico diário de cada papel, que
    /// esta entrega não busca.
    ///
    /// O custo evolui pela mesma regra do custo médio usada em <see cref="Calcular"/>, e por isso
    /// o estado é mantido por ativo dentro do laço: uma venda baixa o custo pelo preço médio
    /// daquele papel naquele momento, não por uma média da carteira inteira.
    /// </remarks>
    public static IReadOnlyList<PontoDeEvolucao> CalcularEvolucao(
        IEnumerable<Movimentacao> movimentacoes,
        DateOnly? desde = null,
        DateOnly? ate = null)
    {
        var estadoPorAtivo = new Dictionary<Guid, (decimal Quantidade, decimal Custo)>();
        var pontos = new List<PontoDeEvolucao>();
        var custoDaCarteira = 0m;

        var ordenadas = movimentacoes
            .Where(movimentacao => ate is null || movimentacao.Data <= ate)
            .OrderBy(movimentacao => movimentacao.Data)
            .ThenBy(movimentacao => movimentacao.Id);

        foreach (var grupo in ordenadas.GroupBy(movimentacao => movimentacao.Data))
        {
            foreach (var movimentacao in grupo)
            {
                var (quantidade, custo) = estadoPorAtivo.GetValueOrDefault(movimentacao.AtivoId);

                switch (movimentacao.Tipo)
                {
                    case TipoMovimentacao.Compra:
                        quantidade += movimentacao.Quantidade;
                        custo += movimentacao.ValorLiquido;
                        custoDaCarteira += movimentacao.ValorLiquido;
                        break;

                    case TipoMovimentacao.Venda:
                        var precoMedio = quantidade > 0 ? custo / quantidade : 0m;
                        var vendida = Math.Min(movimentacao.Quantidade, quantidade);
                        var baixa = precoMedio * vendida;

                        quantidade -= vendida;
                        custo -= baixa;
                        custoDaCarteira -= baixa;
                        break;

                    case TipoMovimentacao.Provento:
                        // Provento não altera custo investido — só a rentabilidade, que não é
                        // o que esta curva mostra.
                        continue;
                }

                estadoPorAtivo[movimentacao.AtivoId] = (quantidade, custo);
            }

            pontos.Add(new PontoDeEvolucao(grupo.Key, Arredondar(custoDaCarteira, CasasMonetarias)));
        }

        // O recorte por `desde` é aplicado só agora, e não no filtro inicial: o custo acumulado no
        // primeiro dia da janela depende de tudo o que veio antes dela. Filtrar na entrada faria a
        // curva de "últimos 30 dias" começar do zero para quem investe há anos.
        return desde is null
            ? pontos
            : [.. pontos.Where(ponto => ponto.Data >= desde)];
    }

    private static decimal Arredondar(decimal valor, int casas) =>
        Math.Round(valor, casas, MidpointRounding.AwayFromZero);

    private static decimal? Arredondar(decimal? valor, int casas) =>
        valor is null ? null : Arredondar(valor.Value, casas);
}
