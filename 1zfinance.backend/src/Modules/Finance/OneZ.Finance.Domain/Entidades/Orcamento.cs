using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.orcamento</c> — limite de gasto de uma categoria em um mês.
/// </summary>
/// <remarks>
/// O limite mora aqui, e não em <see cref="Categoria"/>, porque é por mês: o teto de Alimentação
/// em dezembro não é o mesmo de fevereiro. Unicidade garantida por
/// <c>uq_orcamento_categoria_mes (categoria_id, mes_referencia)</c>.
///
/// As seis métricas da tela (orçado, realizado, comprometido, restante, % consumido, projeção)
/// são calculadas sobre <c>finance.transacao</c> — nada disso é persistido aqui.
/// </remarks>
public class Orcamento : EntidadeBase, IPertenceAoUsuario
{
    private Orcamento() { }

    public Guid UsuarioId { get; private set; }

    public Guid CategoriaId { get; private set; }

    public Categoria Categoria { get; private set; } = null!;

    /// <summary>Primeiro dia do mês orçado. Coluna <c>date</c>.</summary>
    public DateOnly MesReferencia { get; private set; }

    public decimal ValorLimite { get; private set; }

    /// <summary>Se o consumo do limite considera só o realizado ou também o comprometido (D-022).</summary>
    public TipoCalculoOrcamento TipoCalculo { get; private set; }

    public static Orcamento Criar(
        Guid usuarioId,
        Guid categoriaId,
        DateOnly mesReferencia,
        decimal valorLimite,
        TipoCalculoOrcamento tipoCalculo = TipoCalculoOrcamento.Comprometido)
    {
        ExcecaoDeDominio.Exigir(valorLimite > 0, "O valor limite deve ser maior que zero.");

        return new Orcamento
        {
            UsuarioId = usuarioId,
            CategoriaId = categoriaId,
            MesReferencia = new DateOnly(mesReferencia.Year, mesReferencia.Month, 1),
            ValorLimite = valorLimite,
            TipoCalculo = tipoCalculo,
        };
    }

    public void Atualizar(decimal valorLimite, TipoCalculoOrcamento tipoCalculo)
    {
        ExcecaoDeDominio.Exigir(valorLimite > 0, "O valor limite deve ser maior que zero.");

        ValorLimite = valorLimite;
        TipoCalculo = tipoCalculo;
    }
}
