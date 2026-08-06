using System.ComponentModel.DataAnnotations;
using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Domain.Enums;

namespace OneZ.Api.Models.Categorias;

/// <summary>Espelha <c>EntradaCategoria</c> do frontend.</summary>
public sealed record CategoriaRequisicao
{
    [Required(ErrorMessage = "Informe o nome da categoria.")]
    [StringLength(80, ErrorMessage = "O nome da categoria deve ter até 80 caracteres.")]
    public string Nome { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escolha se a categoria é de receita ou de despesa.")]
    public TipoCategoria TipoCategoria { get; init; }

    public Guid? CategoriaPaiId { get; init; }

    /// <summary>
    /// O formato é validado aqui porque também existe como <c>CHECK</c> no banco
    /// (<c>ck_categoria_cor_hex</c>): sem esta validação a cor errada viraria 409 sem explicação
    /// em vez de erro de campo.
    /// </summary>
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "A cor deve estar no formato #RRGGBB.")]
    public string? Cor { get; init; }

    [StringLength(60)]
    public string? Icone { get; init; }

    public bool Ativa { get; init; } = true;

    public DadosDaCategoria ParaContrato() => new(Nome, TipoCategoria, CategoriaPaiId, Cor, Icone, Ativa);
}
