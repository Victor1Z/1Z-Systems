using OneZ.Carteira.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Carteira.Domain.Entidades;

/// <summary>
/// <c>carteira.alocacao_ideal</c> — quanto o usuário quer manter de cada <b>classe</b> de ativo.
/// </summary>
/// <remarks>
/// A meta é por classe e não por papel (C-04): é como alocação de carteira normalmente se pensa
/// ("40% em ações, 30% em FIIs"), e a meta por ticker teria dois defeitos práticos — cadastro
/// tedioso a cada papel novo, e uma soma que quase nunca fecha 100%.
///
/// Uma linha por <c>(carteira, tipo)</c>, garantido por índice único. A soma dos percentuais
/// <b>não</b> é obrigada a fechar 100%: exigir isso travaria o usuário no meio do cadastro, e uma
/// meta parcial ainda é informação útil. O que a soma dá é um aviso na tela, não um erro no banco.
/// </remarks>
public class AlocacaoIdeal : EntidadeBase
{
    private AlocacaoIdeal() { }

    public Guid CarteiraId { get; private set; }

    public CarteiraDeInvestimentos Carteira { get; private set; } = null!;

    public TipoAtivo TipoAtivo { get; private set; }

    /// <summary>Percentual desejado da carteira, de 0 a 100.</summary>
    public decimal PercentualIdeal { get; private set; }

    public static AlocacaoIdeal Criar(Guid carteiraId, TipoAtivo tipoAtivo, decimal percentualIdeal)
    {
        ExigirPercentualValido(percentualIdeal);

        return new AlocacaoIdeal
        {
            CarteiraId = carteiraId,
            TipoAtivo = tipoAtivo,
            PercentualIdeal = percentualIdeal,
        };
    }

    public void DefinirPercentual(decimal percentualIdeal)
    {
        ExigirPercentualValido(percentualIdeal);

        PercentualIdeal = percentualIdeal;
    }

    private static void ExigirPercentualValido(decimal percentual) =>
        ExcecaoDeDominio.Exigir(
            percentual is >= 0 and <= 100,
            "O percentual ideal deve estar entre 0 e 100.");
}
