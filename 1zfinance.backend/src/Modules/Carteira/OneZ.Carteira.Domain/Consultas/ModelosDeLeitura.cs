using OneZ.Carteira.Domain.Enums;

namespace OneZ.Carteira.Domain.Consultas;

/// <summary>
/// Posição consolidada de um papel — tudo derivado das movimentações, nada lido de coluna.
/// </summary>
/// <remarks>
/// Os campos de preço são anuláveis de propósito: a fonte externa pode estar fora do ar, sem
/// token, ou simplesmente não cobrir aquela classe de ativo nesta entrega (C-01). Nesse caso a
/// posição continua íntegra no que é dado próprio — quantidade, custo, preço médio, proventos —
/// e a tela mostra o preço como indisponível em vez de exibir zero, que seria mentira.
/// </remarks>
/// <param name="Quantidade">Saldo de unidades: compras menos vendas.</param>
/// <param name="PrecoMedio">Custo médio de aquisição da posição remanescente, custos incluídos.</param>
/// <param name="CustoTotal">Custo da posição que ainda existe (<c>Quantidade × PrecoMedio</c>).</param>
/// <param name="TotalInvestido">Somatório histórico de tudo o que foi comprado, inclusive o que já foi vendido. É a base da rentabilidade.</param>
/// <param name="ResultadoRealizado">Lucro ou prejuízo já concretizado nas vendas, apurado contra o preço médio da época.</param>
/// <param name="ProventosRecebidos">Dividendos e JCP creditados (C-02).</param>
/// <param name="Variacao">Preço atual menos preço médio, por unidade.</param>
/// <param name="Rentabilidade">Ganho total sobre o total investido, em pontos percentuais. Inclui proventos e resultado realizado.</param>
/// <param name="PercentualDaCarteira">Participação do saldo deste ativo no patrimônio da carteira.</param>
public sealed record PosicaoDoAtivo(
    Guid AtivoId,
    string Codigo,
    TipoAtivo TipoAtivo,
    string? Nome,
    decimal Quantidade,
    decimal PrecoMedio,
    decimal CustoTotal,
    decimal TotalInvestido,
    decimal ResultadoRealizado,
    decimal ProventosRecebidos,
    decimal? PrecoAtual,
    decimal? SaldoAtual,
    decimal? Variacao,
    decimal? VariacaoPercentual,
    decimal? Rentabilidade,
    decimal? PercentualDaCarteira,
    DateTimeOffset? CotacaoAtualizadaEm);

/// <summary>
/// Comparação entre o que a carteira tem e o que o usuário definiu como meta, por classe de
/// ativo (C-04). É daqui que sai o indicador "Comprar?".
/// </summary>
/// <param name="PercentualAtual">Participação real da classe no patrimônio. Nulo quando nenhum ativo da classe pôde ser cotado.</param>
/// <param name="PercentualIdeal">Meta cadastrada. Nulo quando o usuário não definiu meta para a classe.</param>
/// <param name="Comprar">
/// Verdadeiro quando existe meta e a participação atual está <b>abaixo</b> dela. Igual ou acima
/// não vira "vender": rebalancear vendendo tem custo tributário e não é a recomendação implícita
/// que a especificação pede.
/// </param>
/// <param name="ValorParaAtingirMeta">Quanto falta aportar na classe para chegar à meta, mantido o patrimônio atual. Nulo quando não há meta ou já se atingiu.</param>
public sealed record AlocacaoDaClasse(
    TipoAtivo TipoAtivo,
    decimal SaldoAtual,
    decimal? PercentualAtual,
    decimal? PercentualIdeal,
    bool Comprar,
    decimal? ValorParaAtingirMeta);

/// <summary>
/// Um ponto da curva de evolução da carteira.
/// </summary>
/// <remarks>
/// <b>Custo investido, não patrimônio a mercado</b> (C-03). Marcar a mercado no passado exigiria
/// preço histórico diário — importar o COTAHIST da B3, que é arquivo texto de largura fixa em ZIP
/// anual — ou um job de snapshot diário, que o projeto ainda não tem agendador para rodar. A
/// curva de custo responde "quanto eu já coloquei nisso ao longo do tempo", que é uma pergunta
/// legítima e inteiramente calculável com dado próprio.
/// </remarks>
public sealed record PontoDeEvolucao(DateOnly Data, decimal CustoAcumulado);

/// <summary>Consolidado da carteira inteira. É o que a tela de dashboard consome.</summary>
/// <param name="PatrimonioAtual">Soma dos saldos a mercado. Nulo se nenhum ativo pôde ser cotado.</param>
/// <param name="CotacoesIndisponiveis">Quantidade de ativos sem preço atual — a tela avisa em vez de silenciar.</param>
public sealed record ResumoDaCarteira(
    Guid CarteiraId,
    string Nome,
    decimal? PatrimonioAtual,
    decimal CustoTotal,
    decimal TotalInvestido,
    decimal ResultadoRealizado,
    decimal ProventosRecebidos,
    decimal? Rentabilidade,
    int QuantidadeDeAtivos,
    int CotacoesIndisponiveis,
    IReadOnlyList<PosicaoDoAtivo> Posicoes,
    IReadOnlyList<AlocacaoDaClasse> Alocacoes);
