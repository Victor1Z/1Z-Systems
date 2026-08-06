using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Repositorios;

namespace OneZ.Api.Models.Transacoes;

/// <summary>Espelha <c>EntradaTransacao</c> do frontend.</summary>
public sealed record TransacaoRequisicao
{
    [Required(ErrorMessage = "Escolha o tipo do lançamento.")]
    public TipoTransacao TipoTransacao { get; init; }

    [Required(ErrorMessage = "Informe a descrição.")]
    [StringLength(200, ErrorMessage = "A descrição deve ter até 200 caracteres.")]
    public string Descricao { get; init; } = string.Empty;

    [Range(0.01, 999_999_999.99, ErrorMessage = "O valor deve ser maior que zero.")]
    public decimal ValorPrevisto { get; init; }

    public Guid? ContaId { get; init; }

    public Guid? CartaoId { get; init; }

    public Guid? CategoriaId { get; init; }

    [Required(ErrorMessage = "Informe a data de competência.")]
    public DateOnly DataCompetencia { get; init; }

    [Required(ErrorMessage = "Informe a data de vencimento.")]
    public DateOnly DataVencimento { get; init; }

    public FormaPagamento? FormaPagamento { get; init; }

    public bool Essencial { get; init; }

    public bool Fixo { get; init; }

    public bool EntraNoOrcamento { get; init; } = true;

    [StringLength(1000)]
    public string? Observacao { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public DadosDaTransacao ParaContrato() => new(
        TipoTransacao,
        Descricao,
        ValorPrevisto,
        ContaId,
        CartaoId,
        CategoriaId,
        DataCompetencia,
        DataVencimento,
        FormaPagamento,
        Essencial,
        Fixo,
        EntraNoOrcamento,
        Observacao,
        Tags);
}

/// <summary>Espelha <c>EntradaLiquidacao</c>. Sempre o valor total — não há liquidação parcial (D-004).</summary>
public sealed record LiquidacaoRequisicao
{
    [Required(ErrorMessage = "Informe a data da liquidação.")]
    public DateOnly DataLiquidacao { get; init; }

    [Range(0.01, 999_999_999.99, ErrorMessage = "O valor efetivo deve ser maior que zero.")]
    public decimal ValorEfetivo { get; init; }

    public FormaPagamento? FormaPagamento { get; init; }

    public DadosDeLiquidacao ParaContrato() => new(DataLiquidacao, ValorEfetivo, FormaPagamento);
}

/// <summary>Motivo opcional de cancelamento — anexado à observação do lançamento.</summary>
public sealed record CancelamentoRequisicao
{
    [StringLength(500)]
    public string? Motivo { get; init; }
}

/// <summary>Espelha <c>EntradaTransferencia</c>. Cria o par de linhas do D-017.</summary>
public sealed record TransferenciaRequisicao
{
    [Required(ErrorMessage = "Escolha a conta de origem.")]
    public Guid ContaOrigemId { get; init; }

    [Required(ErrorMessage = "Escolha a conta de destino.")]
    public Guid ContaDestinoId { get; init; }

    [Range(0.01, 999_999_999.99, ErrorMessage = "O valor deve ser maior que zero.")]
    public decimal Valor { get; init; }

    [Required]
    public DateOnly DataCompetencia { get; init; }

    [Required]
    public DateOnly DataVencimento { get; init; }

    [Required(ErrorMessage = "Informe a descrição.")]
    [StringLength(200)]
    public string Descricao { get; init; } = string.Empty;

    [StringLength(1000)]
    public string? Observacao { get; init; }

    public DadosDaTransferencia ParaContrato() => new(
        ContaOrigemId,
        ContaDestinoId,
        Valor,
        DataCompetencia,
        DataVencimento,
        Descricao,
        Observacao);
}

/// <summary>
/// Filtros da listagem, vindos da query string. Espelha <c>FiltrosTransacao</c> do frontend.
/// </summary>
/// <remarks>
/// <c>[FromQuery]</c> em cada propriedade é dispensável — o binder já lê da query para tipos
/// simples —, mas explicitar deixa claro no arquivo que este modelo nunca vem em corpo de request.
/// </remarks>
public sealed record FiltrosDeTransacaoRequisicao
{
    [FromQuery] public DateOnly? DataInicio { get; init; }

    [FromQuery] public DateOnly? DataFim { get; init; }

    [FromQuery] public TipoTransacao? TipoTransacao { get; init; }

    [FromQuery] public StatusTransacao? Status { get; init; }

    [FromQuery] public Guid? CategoriaId { get; init; }

    [FromQuery] public Guid? ContaId { get; init; }

    [FromQuery] public bool? SomenteRecorrentes { get; init; }

    [FromQuery] public string? Texto { get; init; }

    [FromQuery]
    [Range(1, int.MaxValue, ErrorMessage = "A página começa em 1.")]
    public int Pagina { get; init; } = 1;

    /// <summary>Teto de 200 para uma tela não conseguir pedir a tabela inteira de uma vez.</summary>
    [FromQuery]
    [Range(1, 200, ErrorMessage = "O tamanho da página deve estar entre 1 e 200.")]
    public int TamanhoPagina { get; init; } = 25;

    public FiltroDeTransacoes ParaContrato() => new()
    {
        DataInicio = DataInicio,
        DataFim = DataFim,
        TipoTransacao = TipoTransacao,
        Status = Status,
        CategoriaId = CategoriaId,
        ContaId = ContaId,
        SomenteRecorrentes = SomenteRecorrentes,
        Texto = Texto,
        Pagina = Pagina,
        TamanhoPagina = TamanhoPagina,
    };
}
