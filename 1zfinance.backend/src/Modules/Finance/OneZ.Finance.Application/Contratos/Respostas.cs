using OneZ.Finance.Domain.Consultas;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Repositorios;

namespace OneZ.Finance.Application.Contratos;

/// <summary>
/// Respostas da API do Finance. Espelham um a um os tipos de
/// <c>1zfinance.frontend/src/modules/finance/types/index.ts</c> — mesmos nomes, mesma
/// nulidade, mesmos enums em PascalCase.
/// </summary>
/// <remarks>
/// Valores monetários são <c>decimal</c> aqui e <b>string</b> no JSON (D-014): um conversor no
/// host serializa todo <c>decimal</c> como texto, porque o frontend tipa
/// <c>Decimal = string</c> justamente para não passar dinheiro por <c>number</c>.
/// </remarks>

/// <summary>Envelope de paginação. Espelha <c>PaginaDe&lt;T&gt;</c> de <c>src/core/api/tipos.ts</c>.</summary>
public sealed record PaginaDe<T>(IReadOnlyList<T> Itens, int Pagina, int TamanhoPagina, int Total, int TotalPaginas)
{
    public static PaginaDe<T> De(IReadOnlyList<T> itens, int pagina, int tamanhoPagina, int total) => new(
        itens,
        pagina,
        tamanhoPagina,
        total,
        // Uma página vazia ainda é "página 1 de 1" para a paginação da tela não desaparecer.
        Math.Max(1, (int)Math.Ceiling(total / (double)tamanhoPagina)));
}

public sealed record ContaResposta(
    Guid Id,
    string Nome,
    TipoConta TipoConta,
    string? Instituicao,
    decimal SaldoInicial,
    DateOnly DataSaldoInicial,
    bool ConsiderarNoPatrimonio,
    bool Ativa)
{
    public static ContaResposta De(Conta conta) => new(
        conta.Id,
        conta.Nome,
        conta.TipoConta,
        conta.Instituicao,
        conta.SaldoInicial,
        conta.DataSaldoInicial,
        conta.ConsiderarNoPatrimonio,
        conta.Ativa);
}

public sealed record SaldoContaResposta(
    Guid ContaId,
    decimal SaldoAtual,
    decimal SaldoProjetado,
    DateOnly DataReferencia)
{
    public static SaldoContaResposta De(SaldoCalculado saldo) => new(
        saldo.ContaId,
        saldo.SaldoAtual,
        saldo.SaldoProjetado,
        saldo.DataReferencia);
}

public sealed record CategoriaResposta(
    Guid Id,
    Guid? CategoriaPaiId,
    string Nome,
    TipoCategoria TipoCategoria,
    string Cor,
    string? Icone,
    bool Ativa)
{
    /// <summary>Cor de reserva para categoria sem cor: o gráfico de gastos exige uma, e o tipo do frontend não aceita nula.</summary>
    public const string CorPadrao = "#94a3b8";

    public static CategoriaResposta De(Categoria categoria) => new(
        categoria.Id,
        categoria.CategoriaPaiId,
        categoria.Nome,
        categoria.TipoCategoria,
        categoria.Cor ?? CorPadrao,
        categoria.Icone,
        categoria.Ativa);
}

public sealed record TransacaoResposta(
    Guid Id,
    Guid? ContaId,
    Guid? CartaoId,
    Guid? CategoriaId,
    Guid? RecorrenciaId,
    Guid? ParcelamentoId,
    Guid? TransferenciaId,
    TipoTransacao TipoTransacao,
    string Descricao,
    decimal ValorPrevisto,
    decimal? ValorEfetivo,
    DateOnly DataCompetencia,
    DateOnly DataVencimento,
    DateOnly? DataLiquidacao,
    StatusTransacao Status,
    FormaPagamento? FormaPagamento,
    bool Essencial,
    bool Fixo,
    bool EntraNoOrcamento,
    short? NumeroParcela,
    short? TotalParcelas,
    IReadOnlyList<string> Tags,
    string? Observacao,
    DateTimeOffset DataCriacao,
    DateTimeOffset? DataAtualizacao,
    string? ContaNome,
    string? CategoriaNome,
    string? CategoriaCor)
{
    /// <summary>
    /// <c>ContaNome</c>, <c>CategoriaNome</c> e <c>CategoriaCor</c> vêm resolvidos para a
    /// listagem não precisar de uma requisição por linha. Exigem que a consulta traga as
    /// navegações carregadas.
    /// </summary>
    public static TransacaoResposta De(Transacao transacao) => new(
        transacao.Id,
        transacao.ContaId,
        transacao.CartaoId,
        transacao.CategoriaId,
        transacao.RecorrenciaId,
        transacao.ParcelamentoId,
        transacao.TransferenciaId,
        transacao.TipoTransacao,
        transacao.Descricao,
        transacao.ValorPrevisto,
        transacao.ValorEfetivo,
        transacao.DataCompetencia,
        transacao.DataVencimento,
        transacao.DataLiquidacao,
        transacao.Status,
        transacao.FormaPagamento,
        transacao.Essencial,
        transacao.Fixo,
        transacao.EntraNoOrcamento,
        transacao.NumeroParcela,
        transacao.TotalParcelas,
        transacao.Tags,
        transacao.Observacao,
        transacao.DataCriacao,
        transacao.DataAtualizacao,
        transacao.Conta?.Nome,
        transacao.Categoria?.Nome,
        transacao.Categoria?.Cor);
}

public sealed record RecorrenciaResposta(
    Guid Id,
    Guid ContaId,
    Guid? CategoriaId,
    FormaPagamento? FormaPagamento,
    TipoTransacao TipoTransacao,
    string Descricao,
    decimal ValorPadrao,
    bool ValorVariavel,
    UnidadeFrequencia UnidadeFrequencia,
    int IntervaloFrequencia,
    DateOnly DataInicio,
    TipoEncerramento TipoEncerramento,
    DateOnly? DataFim,
    int? QuantidadeOcorrencias,
    int? DiaDoMes,
    int? DiaDaSemana,
    RegraDiaInexistente RegraDiaInexistente,
    RegraFimDeSemana RegraFimDeSemana,
    bool ConsiderarFeriados,
    DateOnly? ProximaExecucao,
    bool Ativa,
    int OcorrenciasGeradas)
{
    public static RecorrenciaResposta De(Recorrencia recorrencia) => new(
        recorrencia.Id,
        recorrencia.ContaId,
        recorrencia.CategoriaId,
        recorrencia.FormaPagamento,
        recorrencia.TipoTransacao,
        recorrencia.Descricao,
        recorrencia.ValorPadrao,
        recorrencia.ValorVariavel,
        recorrencia.UnidadeFrequencia,
        recorrencia.IntervaloFrequencia,
        recorrencia.DataInicio,
        recorrencia.TipoEncerramento,
        recorrencia.DataFim,
        recorrencia.QuantidadeOcorrencias,
        recorrencia.DiaDoMes,
        recorrencia.DiaDaSemana,
        recorrencia.RegraDiaInexistente,
        recorrencia.RegraFimDeSemana,
        recorrencia.ConsiderarFeriados,
        recorrencia.ProximaExecucao,
        recorrencia.Ativa,
        recorrencia.OcorrenciasGeradas);
}

public sealed record ParcelamentoResposta(
    Guid Id,
    string Descricao,
    decimal ValorTotal,
    int QuantidadeParcelas,
    DateOnly DataPrimeiraParcela,
    int IntervaloMeses,
    Guid? ContaId,
    Guid? CartaoId,
    StatusParcelamento Status,
    int ParcelasPagas)
{
    public static ParcelamentoResposta De(Parcelamento parcelamento, int parcelasPagas) => new(
        parcelamento.Id,
        parcelamento.Descricao,
        parcelamento.ValorTotal,
        parcelamento.QuantidadeParcelas,
        parcelamento.DataPrimeiraParcela,
        parcelamento.IntervaloMeses,
        parcelamento.ContaId,
        parcelamento.CartaoId,
        parcelamento.Status,
        parcelasPagas);
}

/// <param name="MesReferencia">Formato <c>yyyy-MM</c>, o mesmo que o seletor de mês envia.</param>
public sealed record ResumoMensalResposta(
    string MesReferencia,
    decimal ReceitasPrevistas,
    decimal ReceitasRealizadas,
    decimal DespesasPrevistas,
    decimal DespesasRealizadas,
    decimal SaldoRealizado,
    decimal SaldoProjetado,
    decimal Patrimonio,
    int QuantidadeAtrasadas,
    decimal ValorAtrasado);

public sealed record PontoFluxoCaixaResposta(
    DateOnly Data,
    decimal Entradas,
    decimal Saidas,
    decimal SaldoAcumulado,
    bool Projetado)
{
    public static PontoFluxoCaixaResposta De(PontoDeFluxo ponto) => new(
        ponto.Data,
        ponto.Entradas,
        ponto.Saidas,
        ponto.SaldoAcumulado,
        ponto.Projetado);
}

/// <param name="CategoriaId">Guid da categoria ou <c>sem-categoria</c> — o gráfico precisa de uma chave estável para a fatia das despesas sem classificação.</param>
/// <param name="Participacao">Fração de 0 a 1 sobre o total do mês. É proporção, não dinheiro: fica <c>number</c> no JSON.</param>
public sealed record GastoPorCategoriaResposta(
    string CategoriaId,
    string CategoriaNome,
    string Cor,
    decimal Valor,
    double Participacao)
{
    public const string ChaveSemCategoria = "sem-categoria";

    public static GastoPorCategoriaResposta De(GastoDeCategoria gasto, decimal total) => new(
        gasto.CategoriaId?.ToString() ?? ChaveSemCategoria,
        gasto.CategoriaNome ?? "Sem categoria",
        gasto.Cor ?? CategoriaResposta.CorPadrao,
        gasto.Valor,
        total > 0 ? (double)(gasto.Valor / total) : 0d);
}

/// <summary>Retorno de <c>POST /finance/recorrencias/{id}/gerar-ocorrencias</c>.</summary>
public sealed record GeracaoDeOcorrenciasResposta(int Geradas);

/// <summary>Página de transações já convertida para o contrato da API.</summary>
public static class PaginaDeTransacoesExtensoes
{
    public static PaginaDe<TransacaoResposta> ParaResposta(this PaginaDeTransacoes pagina) =>
        PaginaDe<TransacaoResposta>.De(
            [.. pagina.Itens.Select(TransacaoResposta.De)],
            pagina.Pagina,
            pagina.TamanhoPagina,
            pagina.Total);
}
