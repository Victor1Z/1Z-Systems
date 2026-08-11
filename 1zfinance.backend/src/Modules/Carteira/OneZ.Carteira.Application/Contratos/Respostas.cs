using System.Globalization;
using OneZ.Carteira.Domain.Consultas;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Enums;

namespace OneZ.Carteira.Application.Contratos;

/// <summary>
/// Respostas da API do 1Z Carteira. Espelham um a um os tipos de
/// <c>1zfinance.frontend/src/modules/carteira/types/index.ts</c>.
/// </summary>
/// <remarks>
/// Valor monetário é <c>decimal</c> aqui e string no JSON (D-014), pelo conversor do host.
///
/// <b>Quantidade é exceção e sai como <c>string</c> já formatada.</b> O conversor global escreve
/// todo <c>decimal</c> com <c>"F2"</c>, o que é correto para dinheiro e destrutivo para
/// quantidade: 0,00000001 BTC viraria <c>"0.00"</c> e a posição desapareceria da tela. Formatar
/// aqui resolve sem tocar num conversor compartilhado por todos os módulos — e o frontend já
/// tipa todo número como string, então o contrato não fica estranho do outro lado.
/// </remarks>

/// <summary>Envelope de paginação. Espelha <c>PaginaDe&lt;T&gt;</c> de <c>src/core/api/tipos.ts</c>.</summary>
public sealed record PaginaDe<T>(IReadOnlyList<T> Itens, int Pagina, int TamanhoPagina, int Total, int TotalPaginas)
{
    public static PaginaDe<T> De(IReadOnlyList<T> itens, int pagina, int tamanhoPagina, int total) => new(
        itens,
        pagina,
        tamanhoPagina,
        total,
        Math.Max(1, (int)Math.Ceiling(total / (double)tamanhoPagina)));
}

/// <summary>Formatação de quantidade — ver a nota de exceção no topo do arquivo.</summary>
internal static class FormatoDeQuantidade
{
    /// <summary>
    /// Até oito casas, sem zeros à direita: 100 sai <c>"100"</c> e 0,00000001 sai
    /// <c>"0.00000001"</c>. Sempre em cultura invariante — JSON não tem vírgula decimal.
    /// </summary>
    internal static string Formatar(decimal quantidade) =>
        quantidade.ToString("0.########", CultureInfo.InvariantCulture);
}

public sealed record CarteiraResposta(
    Guid Id,
    string Nome,
    string? Descricao,
    bool Ativa,
    bool Selecionada)
{
    public static CarteiraResposta De(CarteiraDeInvestimentos carteira, bool selecionada = false) => new(
        carteira.Id,
        carteira.Nome,
        carteira.Descricao,
        carteira.Ativa,
        selecionada);
}

public sealed record AtivoResposta(Guid Id, string Codigo, TipoAtivo TipoAtivo, string? Nome)
{
    public static AtivoResposta De(Ativo ativo) => new(ativo.Id, ativo.Codigo, ativo.TipoAtivo, ativo.Nome);
}

/// <summary>
/// Posição consolidada de um papel. Os campos de preço são anuláveis — ver
/// <see cref="PosicaoDoAtivo"/> para o porquê.
/// </summary>
public sealed record PosicaoResposta(
    Guid AtivoId,
    string Codigo,
    TipoAtivo TipoAtivo,
    string? Nome,
    string Quantidade,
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
    DateTimeOffset? CotacaoAtualizadaEm)
{
    public static PosicaoResposta De(PosicaoDoAtivo posicao) => new(
        posicao.AtivoId,
        posicao.Codigo,
        posicao.TipoAtivo,
        posicao.Nome,
        FormatoDeQuantidade.Formatar(posicao.Quantidade),
        posicao.PrecoMedio,
        posicao.CustoTotal,
        posicao.TotalInvestido,
        posicao.ResultadoRealizado,
        posicao.ProventosRecebidos,
        posicao.PrecoAtual,
        posicao.SaldoAtual,
        posicao.Variacao,
        posicao.VariacaoPercentual,
        posicao.Rentabilidade,
        posicao.PercentualDaCarteira,
        posicao.CotacaoAtualizadaEm);
}

public sealed record AlocacaoResposta(
    TipoAtivo TipoAtivo,
    decimal SaldoAtual,
    decimal? PercentualAtual,
    decimal? PercentualIdeal,
    bool Comprar,
    decimal? ValorParaAtingirMeta)
{
    public static AlocacaoResposta De(AlocacaoDaClasse alocacao) => new(
        alocacao.TipoAtivo,
        alocacao.SaldoAtual,
        alocacao.PercentualAtual,
        alocacao.PercentualIdeal,
        alocacao.Comprar,
        alocacao.ValorParaAtingirMeta);
}

public sealed record MovimentacaoResposta(
    Guid Id,
    Guid CarteiraId,
    Guid AtivoId,
    string Codigo,
    TipoAtivo TipoAtivo,
    TipoMovimentacao Tipo,
    DateOnly Data,
    string Quantidade,
    decimal PrecoUnitario,
    decimal OutrosCustos,
    decimal ValorBruto,
    decimal ValorLiquido,
    string? Observacao)
{
    /// <summary>Exige <c>Movimentacao.Ativo</c> carregado — os repositórios fazem o <c>Include</c>.</summary>
    public static MovimentacaoResposta De(Movimentacao movimentacao) => new(
        movimentacao.Id,
        movimentacao.CarteiraId,
        movimentacao.AtivoId,
        movimentacao.Ativo.Codigo,
        movimentacao.Ativo.TipoAtivo,
        movimentacao.Tipo,
        movimentacao.Data,
        FormatoDeQuantidade.Formatar(movimentacao.Quantidade),
        movimentacao.PrecoUnitario,
        movimentacao.OutrosCustos,
        movimentacao.ValorBruto,
        movimentacao.ValorLiquido,
        movimentacao.Observacao);
}

public sealed record PontoDeEvolucaoResposta(DateOnly Data, decimal CustoAcumulado)
{
    public static PontoDeEvolucaoResposta De(PontoDeEvolucao ponto) => new(ponto.Data, ponto.CustoAcumulado);
}

/// <summary>Consolidado da carteira — o payload do dashboard.</summary>
public sealed record ResumoDaCarteiraResposta(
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
    IReadOnlyList<PosicaoResposta> Posicoes,
    IReadOnlyList<AlocacaoResposta> Alocacoes)
{
    public static ResumoDaCarteiraResposta De(ResumoDaCarteira resumo) => new(
        resumo.CarteiraId,
        resumo.Nome,
        resumo.PatrimonioAtual,
        resumo.CustoTotal,
        resumo.TotalInvestido,
        resumo.ResultadoRealizado,
        resumo.ProventosRecebidos,
        resumo.Rentabilidade,
        resumo.QuantidadeDeAtivos,
        resumo.CotacoesIndisponiveis,
        [.. resumo.Posicoes.Select(PosicaoResposta.De)],
        [.. resumo.Alocacoes.Select(AlocacaoResposta.De)]);
}

/// <summary>
/// Preço sugerido na tela de nova movimentação. Nulo quando a fonte não cobre a classe ou está
/// indisponível — a tela deixa o campo em branco para o usuário digitar.
/// </summary>
public sealed record CotacaoResposta(
    string Codigo,
    string? Nome,
    decimal? Preco,
    decimal? VariacaoPercentualNoDia,
    DateTimeOffset? AtualizadoEm);
