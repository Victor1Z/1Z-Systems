using OneZ.Carteira.Domain.Enums;

namespace OneZ.Carteira.Application.Contratos;

/// <summary>
/// Payloads de escrita. Espelham os tipos <c>Entrada*</c> do frontend
/// (<c>src/modules/carteira/types/index.ts</c>).
/// </summary>
/// <remarks>
/// Mesma divisão de responsabilidade do Finance: validação de <b>forma</b> nos modelos de request
/// da Api, com <c>DataAnnotations</c>, virando 422; validação de <b>regra</b> no caso de uso e na
/// entidade.
/// </remarks>

public sealed record DadosDaCarteira(string Nome, string? Descricao, bool Ativa);

/// <summary>
/// Uma movimentação de compra ou venda.
/// </summary>
/// <remarks>
/// O ativo é identificado por <b>código e tipo</b>, não por id: quem lança não escolhe um ativo
/// numa lista, digita "PETR4" na tela de movimentação. O ativo é criado se ainda não existir na
/// carteira, e reaproveitado se existir.
/// </remarks>
public sealed record DadosDoNegocio(
    string Codigo,
    TipoAtivo TipoAtivo,
    TipoMovimentacao Tipo,
    DateOnly Data,
    decimal Quantidade,
    decimal PrecoUnitario,
    decimal OutrosCustos,
    string? Observacao);

/// <summary>
/// Um provento recebido (dividendo ou JCP). O usuário informa um valor só — não faz sentido pedir
/// quantidade e preço unitário de um crédito em conta.
/// </summary>
public sealed record DadosDoProvento(
    string Codigo,
    TipoAtivo TipoAtivo,
    DateOnly Data,
    decimal Valor,
    string? Observacao);

/// <summary>Correção de um lançamento já existente. Tipo e ativo não mudam — ver <c>Movimentacao.Atualizar</c>.</summary>
public sealed record DadosDeCorrecaoDaMovimentacao(
    DateOnly Data,
    decimal Quantidade,
    decimal PrecoUnitario,
    decimal OutrosCustos,
    string? Observacao);

/// <summary>
/// Metas de alocação da carteira, sempre <b>completas</b>: a lista enviada passa a ser a
/// alocação da carteira, e classe ausente da lista tem a meta removida.
/// </summary>
/// <remarks>
/// Substituição no lugar de <c>PATCH</c> por classe porque é assim que a tela funciona — o
/// usuário arrasta os percentuais das classes juntos e salva uma vez. Um endpoint por classe
/// exigiria da tela orquestrar N chamadas e tratar sucesso parcial.
/// </remarks>
public sealed record DadosDaAlocacao(IReadOnlyList<MetaDaClasse> Metas);

public sealed record MetaDaClasse(TipoAtivo TipoAtivo, decimal PercentualIdeal);

/// <summary>Recorte de período do dashboard. Nulo dos dois lados significa "desde sempre".</summary>
public sealed record PeriodoDoDashboard(DateOnly? Desde, DateOnly? Ate);
