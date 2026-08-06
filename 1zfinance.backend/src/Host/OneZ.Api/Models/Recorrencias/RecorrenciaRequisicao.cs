using System.ComponentModel.DataAnnotations;
using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Domain.Enums;

namespace OneZ.Api.Models.Recorrencias;

/// <summary>Espelha <c>EntradaRecorrencia</c> do frontend.</summary>
/// <remarks>
/// Não é <c>sealed</c> porque a edição de série reaproveita todos estes campos e acrescenta o
/// escopo — ver <see cref="AtualizacaoDeRecorrenciaRequisicao"/>.
/// </remarks>
public record RecorrenciaRequisicao
{
    /// <summary>Só receita ou despesa — transferência recorrente não é modelada.</summary>
    [Required(ErrorMessage = "Escolha o tipo do lançamento.")]
    public TipoTransacao TipoTransacao { get; init; }

    [Required(ErrorMessage = "Informe a descrição.")]
    [StringLength(200)]
    public string Descricao { get; init; } = string.Empty;

    [Range(0.01, 999_999_999.99, ErrorMessage = "O valor padrão deve ser maior que zero.")]
    public decimal ValorPadrao { get; init; }

    /// <summary>Conta de energia: a ocorrência nasce com o valor padrão e o real é informado na liquidação.</summary>
    public bool ValorVariavel { get; init; }

    [Required(ErrorMessage = "Escolha a conta.")]
    public Guid ContaId { get; init; }

    public Guid? CategoriaId { get; init; }

    public FormaPagamento? FormaPagamento { get; init; }

    [Required(ErrorMessage = "Escolha a frequência.")]
    public UnidadeFrequencia UnidadeFrequencia { get; init; }

    /// <summary>Combinado com a unidade: <c>Mes</c> + 3 é trimestral.</summary>
    [Range(1, 365, ErrorMessage = "O intervalo deve ser de 1 a 365.")]
    public int IntervaloFrequencia { get; init; } = 1;

    [Required(ErrorMessage = "Informe a data de início.")]
    public DateOnly DataInicio { get; init; }

    [Required(ErrorMessage = "Escolha como a série termina.")]
    public TipoEncerramento TipoEncerramento { get; init; }

    /// <summary>
    /// A coerência entre <c>TipoEncerramento</c>, <c>DataFim</c> e <c>QuantidadeOcorrencias</c> é
    /// validada na entidade (e por <c>ck_recorrencia_encerramento_coerente</c> no banco): é regra
    /// de negócio condicional, não formato de campo.
    /// </summary>
    public DateOnly? DataFim { get; init; }

    [Range(1, 600, ErrorMessage = "A quantidade de ocorrências deve ser de 1 a 600.")]
    public int? QuantidadeOcorrencias { get; init; }

    /// <summary>Padrão do sistema é <c>UltimoDiaDoMes</c> (D-013) — dia 31 em fevereiro cai no dia 28 ou 29.</summary>
    public RegraDiaInexistente RegraDiaInexistente { get; init; } = RegraDiaInexistente.UltimoDiaDoMes;

    public RegraFimDeSemana RegraFimDeSemana { get; init; } = RegraFimDeSemana.Manter;

    public bool ConsiderarFeriados { get; init; } = true;

    public DadosDaRecorrencia ParaContrato() => new(
        TipoTransacao,
        Descricao,
        ValorPadrao,
        ValorVariavel,
        ContaId,
        CategoriaId,
        FormaPagamento,
        UnidadeFrequencia,
        IntervaloFrequencia,
        DataInicio,
        TipoEncerramento,
        DataFim,
        QuantidadeOcorrencias,
        RegraDiaInexistente,
        RegraFimDeSemana,
        ConsiderarFeriados);
}

/// <summary>
/// Edição de série: os mesmos dados mais o <c>escopo</c>, que o frontend envia no mesmo corpo
/// (<c>{ ...entrada, escopo }</c>).
/// </summary>
/// <remarks>
/// O escopo é obrigatório e não tem padrão. Assumir um valor aqui — qualquer um — significaria
/// alterar ocorrência que o usuário não pediu para alterar, e é justamente o que a lacuna L-10
/// registra como decisão dele, não do sistema.
/// </remarks>
public sealed record AtualizacaoDeRecorrenciaRequisicao : RecorrenciaRequisicao
{
    [Required(ErrorMessage = "Informe o escopo da alteração: somenteEsta, estaEProximas ou todaSerie.")]
    public EscopoRecorrencia? Escopo { get; init; }
}
