using OneZ.Finance.Domain.Enums;

namespace OneZ.Finance.Application.Contratos;

/// <summary>
/// Payloads de escrita. Espelham os tipos <c>Entrada*</c> do frontend
/// (<c>src/modules/finance/types/index.ts</c>).
/// </summary>
/// <remarks>
/// A validação de <b>forma</b> (obrigatório, tamanho, faixa) fica nos modelos de request da Api,
/// com <c>DataAnnotations</c>, para virar 422 com o dicionário <c>errors</c>. A validação de
/// <b>regra</b> (categoria de receita em despesa, conta inativa) fica no caso de uso e na
/// entidade. São dois tipos de erro diferentes e o frontend os trata de formas diferentes.
/// </remarks>

public sealed record DadosDaConta(
    string Nome,
    TipoConta TipoConta,
    string? Instituicao,
    decimal SaldoInicial,
    DateOnly DataSaldoInicial,
    bool ConsiderarNoPatrimonio,
    bool Ativa);

public sealed record DadosDaCategoria(
    string Nome,
    TipoCategoria TipoCategoria,
    Guid? CategoriaPaiId,
    string? Cor,
    string? Icone,
    bool Ativa);

public sealed record DadosDaTransacao(
    TipoTransacao TipoTransacao,
    string Descricao,
    decimal ValorPrevisto,
    Guid? ContaId,
    Guid? CartaoId,
    Guid? CategoriaId,
    DateOnly DataCompetencia,
    DateOnly DataVencimento,
    FormaPagamento? FormaPagamento,
    bool Essencial,
    bool Fixo,
    bool EntraNoOrcamento,
    string? Observacao,
    IReadOnlyList<string>? Tags);

/// <summary>D-004: liquidação é sempre do valor total — não existe pagamento parcial.</summary>
public sealed record DadosDeLiquidacao(
    DateOnly DataLiquidacao,
    decimal ValorEfetivo,
    FormaPagamento? FormaPagamento);

public sealed record DadosDaTransferencia(
    Guid ContaOrigemId,
    Guid ContaDestinoId,
    decimal Valor,
    DateOnly DataCompetencia,
    DateOnly DataVencimento,
    string Descricao,
    string? Observacao);

public sealed record DadosDaRecorrencia(
    TipoTransacao TipoTransacao,
    string Descricao,
    decimal ValorPadrao,
    bool ValorVariavel,
    Guid ContaId,
    Guid? CategoriaId,
    FormaPagamento? FormaPagamento,
    UnidadeFrequencia UnidadeFrequencia,
    int IntervaloFrequencia,
    DateOnly DataInicio,
    TipoEncerramento TipoEncerramento,
    DateOnly? DataFim,
    int? QuantidadeOcorrencias,
    RegraDiaInexistente RegraDiaInexistente,
    RegraFimDeSemana RegraFimDeSemana,
    bool ConsiderarFeriados);

/// <summary>
/// Escopo obrigatório em edição e exclusão de série (lacuna L-10). Sem ele o backend não sabe se
/// a mudança vale para uma ocorrência ou para a série inteira — e adivinhar erraria metade das vezes.
/// </summary>
public enum EscopoRecorrencia
{
    /// <summary>Só a próxima ocorrência ainda não liquidada. A regra da série não muda.</summary>
    SomenteEsta,

    /// <summary>A regra muda e as ocorrências futuras não liquidadas são refeitas.</summary>
    EstaEProximas,

    /// <summary>A regra muda e <b>toda</b> ocorrência não liquidada é refeita, inclusive as passadas.</summary>
    TodaSerie,
}
