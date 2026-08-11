using System.ComponentModel.DataAnnotations;
using OneZ.Carteira.Application.Contratos;
using OneZ.Carteira.Domain.Enums;

namespace OneZ.Api.Models.Carteiras;

/// <summary>Espelha <c>EntradaCarteira</c> do frontend.</summary>
public sealed record CarteiraRequisicao
{
    [Required(ErrorMessage = "Informe o nome da carteira.")]
    [StringLength(120, ErrorMessage = "O nome da carteira deve ter até 120 caracteres.")]
    public string Nome { get; init; } = string.Empty;

    [StringLength(500, ErrorMessage = "A descrição deve ter até 500 caracteres.")]
    public string? Descricao { get; init; }

    public bool Ativa { get; init; } = true;

    public DadosDaCarteira ParaContrato() => new(Nome, Descricao, Ativa);
}

/// <summary>Espelha <c>EntradaNegocio</c> do frontend — uma compra ou uma venda.</summary>
public sealed record NegocioRequisicao
{
    [Required(ErrorMessage = "Informe o código do ativo.")]
    [StringLength(20, ErrorMessage = "O código do ativo deve ter até 20 caracteres.")]
    public string Codigo { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escolha o tipo do ativo.")]
    public TipoAtivo TipoAtivo { get; init; }

    [Required(ErrorMessage = "Escolha se é compra ou venda.")]
    public TipoMovimentacao Tipo { get; init; }

    [Required(ErrorMessage = "Informe a data da transação.")]
    public DateOnly Data { get; init; }

    // O limite superior não é decoração: quantidade absurda costuma ser preço digitado no campo
    // errado, e o erro de forma é mais claro que um patrimônio de trilhões na tela.
    [Range(typeof(decimal), "0.00000001", "999999999", ErrorMessage = "A quantidade deve ser maior que zero.")]
    public decimal Quantidade { get; init; }

    [Range(typeof(decimal), "0.000001", "999999999", ErrorMessage = "O preço deve ser maior que zero.")]
    public decimal PrecoUnitario { get; init; }

    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "Outros custos não podem ser negativos.")]
    public decimal OutrosCustos { get; init; }

    [StringLength(500)]
    public string? Observacao { get; init; }

    public DadosDoNegocio ParaContrato() => new(
        Codigo,
        TipoAtivo,
        Tipo,
        Data,
        Quantidade,
        PrecoUnitario,
        OutrosCustos,
        Observacao);
}

/// <summary>Espelha <c>EntradaProvento</c> do frontend — dividendo ou JCP recebido.</summary>
public sealed record ProventoRequisicao
{
    [Required(ErrorMessage = "Informe o código do ativo.")]
    [StringLength(20)]
    public string Codigo { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escolha o tipo do ativo.")]
    public TipoAtivo TipoAtivo { get; init; }

    [Required(ErrorMessage = "Informe a data do crédito.")]
    public DateOnly Data { get; init; }

    [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "O valor do provento deve ser maior que zero.")]
    public decimal Valor { get; init; }

    [StringLength(500)]
    public string? Observacao { get; init; }

    public DadosDoProvento ParaContrato() => new(Codigo, TipoAtivo, Data, Valor, Observacao);
}

/// <summary>Correção de um lançamento. Tipo e ativo não estão aqui de propósito — ver <c>Movimentacao.Atualizar</c>.</summary>
public sealed record CorrecaoDeMovimentacaoRequisicao
{
    [Required(ErrorMessage = "Informe a data.")]
    public DateOnly Data { get; init; }

    [Range(typeof(decimal), "0.00000001", "999999999", ErrorMessage = "A quantidade deve ser maior que zero.")]
    public decimal Quantidade { get; init; } = 1;

    [Range(typeof(decimal), "0.000001", "999999999", ErrorMessage = "O preço deve ser maior que zero.")]
    public decimal PrecoUnitario { get; init; }

    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "Outros custos não podem ser negativos.")]
    public decimal OutrosCustos { get; init; }

    [StringLength(500)]
    public string? Observacao { get; init; }

    public DadosDeCorrecaoDaMovimentacao ParaContrato() => new(
        Data,
        Quantidade,
        PrecoUnitario,
        OutrosCustos,
        Observacao);
}

/// <summary>Correção da classificação de um ativo já cadastrado. O código não muda.</summary>
public sealed record AtivoRequisicao
{
    [Required(ErrorMessage = "Escolha o tipo do ativo.")]
    public TipoAtivo TipoAtivo { get; init; }

    [StringLength(160)]
    public string? Nome { get; init; }
}

/// <summary>Alocação ideal por classe. A lista enviada substitui a alocação inteira da carteira.</summary>
public sealed record AlocacaoRequisicao
{
    [Required]
    public IReadOnlyList<MetaRequisicao> Metas { get; init; } = [];

    public DadosDaAlocacao ParaContrato() => new(
        [.. Metas.Select(meta => new MetaDaClasse(meta.TipoAtivo, meta.PercentualIdeal))]);
}

public sealed record MetaRequisicao
{
    [Required(ErrorMessage = "Escolha a classe de ativo.")]
    public TipoAtivo TipoAtivo { get; init; }

    [Range(typeof(decimal), "0", "100", ErrorMessage = "O percentual ideal deve estar entre 0 e 100.")]
    public decimal PercentualIdeal { get; init; }
}
