using System.ComponentModel.DataAnnotations;
using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Domain.Enums;

namespace OneZ.Api.Models.Importacoes;

/// <summary>
/// Envio do arquivo de extrato. É <c>multipart/form-data</c>, e não JSON: o conteúdo é binário e
/// embutir base64 num corpo JSON cresceria o payload em um terço sem ganho nenhum.
/// </summary>
public sealed record PreviaDeImportacaoRequisicao
{
    /// <summary>Teto de tamanho do arquivo. Um extrato mensal de conta movimentada não passa de algumas centenas de KB.</summary>
    public const long TamanhoMaximoEmBytes = 10 * 1024 * 1024;

    [Required(ErrorMessage = "Escolha a conta que receberá os lançamentos.")]
    public Guid ContaId { get; init; }

    [Required(ErrorMessage = "Envie o arquivo do extrato.")]
    public IFormFile Arquivo { get; init; } = null!;
}

/// <summary>Espelha <c>AjusteItemImportacao</c> do frontend.</summary>
public sealed record AjusteDeItemRequisicao
{
    [Required]
    public Guid ItemId { get; init; }

    /// <summary>Padrão <c>true</c>: ajuste enviado sem este campo é correção, não descarte.</summary>
    public bool Incluir { get; init; } = true;

    [Required(ErrorMessage = "Informe a classificação da linha.")]
    public ClassificacaoDeImportacao Classificacao { get; init; }

    public Guid? CategoriaId { get; init; }

    public Guid? ContaContrapartidaId { get; init; }

    public AjusteDeItemDeImportacao ParaContrato() => new(
        ItemId,
        Incluir,
        Classificacao,
        CategoriaId,
        ContaContrapartidaId);
}

/// <summary>Espelha <c>EntradaConfirmacaoImportacao</c>.</summary>
public sealed record ConfirmacaoDeImportacaoRequisicao
{
    /// <summary>Só as linhas que o usuário mexeu. As demais entram como a prévia as classificou.</summary>
    public IReadOnlyList<AjusteDeItemRequisicao> Ajustes { get; init; } = [];

    /// <summary>
    /// Padrão <c>true</c> — extrato só traz o que já aconteceu, e é o que faz o saldo fechar com
    /// o <c>LEDGERBAL</c> do arquivo. Ver <c>Transacao.CriarDeImportacao</c>.
    /// </summary>
    public bool LancarComoLiquidada { get; init; } = true;

    public DadosDaConfirmacaoDeImportacao ParaContrato() => new(
        [.. Ajustes.Select(ajuste => ajuste.ParaContrato())],
        LancarComoLiquidada);
}

/// <summary>Espelha <c>EntradaRegraImportacao</c>.</summary>
public sealed record RegraDeImportacaoRequisicao
{
    [Required(ErrorMessage = "Informe o trecho a procurar na descrição do extrato.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "O padrão deve ter entre 2 e 120 caracteres.")]
    public string Padrao { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escolha como o padrão deve ser comparado.")]
    public TipoCorrespondencia TipoCorrespondencia { get; init; } = TipoCorrespondencia.Contem;

    [Required(ErrorMessage = "Informe o que a regra classifica.")]
    public ClassificacaoDeImportacao Classificacao { get; init; }

    public Guid? CategoriaId { get; init; }

    public bool Ativa { get; init; } = true;

    [StringLength(120)]
    public string? Descricao { get; init; }

    public DadosDaRegraDeImportacao ParaContrato() => new(
        Padrao,
        TipoCorrespondencia,
        Classificacao,
        CategoriaId,
        Ativa,
        Descricao);
}
