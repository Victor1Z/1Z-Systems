using System.ComponentModel.DataAnnotations;
using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Domain.Enums;

namespace OneZ.Api.Models.Contas;

/// <summary>Espelha <c>EntradaConta</c> do frontend.</summary>
public sealed record ContaRequisicao
{
    [Required(ErrorMessage = "Informe o nome da conta.")]
    [StringLength(120, ErrorMessage = "O nome da conta deve ter até 120 caracteres.")]
    public string Nome { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escolha o tipo da conta.")]
    public TipoConta TipoConta { get; init; }

    [StringLength(120)]
    public string? Instituicao { get; init; }

    /// <summary>
    /// Aceita negativo: conta corrente com limite usado começa no vermelho, e forçar zero faria o
    /// patrimônio nascer errado.
    /// </summary>
    public decimal SaldoInicial { get; init; }

    [Required(ErrorMessage = "Informe a data do saldo inicial.")]
    public DateOnly DataSaldoInicial { get; init; }

    public bool ConsiderarNoPatrimonio { get; init; } = true;

    public bool Ativa { get; init; } = true;

    public DadosDaConta ParaContrato() => new(
        Nome,
        TipoConta,
        Instituicao,
        SaldoInicial,
        DataSaldoInicial,
        ConsiderarNoPatrimonio,
        Ativa);
}
