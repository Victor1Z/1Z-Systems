using System.ComponentModel.DataAnnotations;

namespace OneZ.Api.Models.Modulos;

/// <summary>
/// Corpo de <c>PUT /api/v1/core/modulos/{codigo}</c>. Espelha o payload de
/// <c>modulosApi.alternar</c>.
/// </summary>
public sealed record AlternarModuloRequisicao
{
    [Required(ErrorMessage = "Informe se o módulo deve ficar ativo.")]
    public bool? Ativo { get; init; }
}
