using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.meta_financeira</c> — objetivo com valor-alvo e prazo (reserva de emergência,
/// viagem, quitar dívida).
/// </summary>
/// <remarks>
/// A fronteira com o futuro módulo 1Z Goals fica <b>em aberto</b> por decisão explícita (D-021):
/// meta financeira é caso particular de meta pessoal, mas essa unificação só será decidida quando
/// o 1Z Goals entrar no roadmap (Etapa 4). Até lá a entidade vive no Finance.
/// </remarks>
public class MetaFinanceira : EntidadeBase, IPertenceAoUsuario
{
    private MetaFinanceira() { }

    public Guid UsuarioId { get; private set; }

    public string Nome { get; private set; } = null!;

    public decimal ValorAlvo { get; private set; }

    /// <summary>Quanto já foi acumulado. Alimentado por aportes registrados pelo usuário.</summary>
    public decimal ValorAtual { get; private set; }

    public DateOnly? DataAlvo { get; private set; }

    /// <summary>Conta onde o dinheiro da meta é guardado. Opcional.</summary>
    public Guid? ContaId { get; private set; }

    public Conta? Conta { get; private set; }

    public StatusMetaFinanceira Status { get; private set; }

    public static MetaFinanceira Criar(
        Guid usuarioId,
        string nome,
        decimal valorAlvo,
        DateOnly? dataAlvo,
        Guid? contaId,
        decimal valorAtual = 0m)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nome), "O nome da meta é obrigatório.");
        ExcecaoDeDominio.Exigir(valorAlvo > 0, "O valor alvo deve ser maior que zero.");
        ExcecaoDeDominio.Exigir(valorAtual >= 0, "O valor atual não pode ser negativo.");

        return new MetaFinanceira
        {
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            ValorAlvo = valorAlvo,
            ValorAtual = valorAtual,
            DataAlvo = dataAlvo,
            ContaId = contaId,
            Status = StatusMetaFinanceira.EmAndamento,
        };
    }

    public void RegistrarAporte(decimal valor)
    {
        ExcecaoDeDominio.Exigir(Status == StatusMetaFinanceira.EmAndamento, "Meta encerrada não recebe aporte.");
        ExcecaoDeDominio.Exigir(valor > 0, "O aporte deve ser maior que zero.");

        ValorAtual += valor;

        if (ValorAtual >= ValorAlvo)
        {
            Status = StatusMetaFinanceira.Concluida;
        }
    }

    /// <summary>
    /// Quanto guardar por mês para chegar ao alvo no prazo. <c>null</c> quando não há data-alvo
    /// ou o prazo já passou — nesses casos a tela mostra o valor faltante, não uma parcela.
    /// </summary>
    public decimal? ContribuicaoMensalNecessaria(DateOnly hoje)
    {
        if (DataAlvo is null || Status != StatusMetaFinanceira.EmAndamento)
        {
            return null;
        }

        var mesesRestantes = ((DataAlvo.Value.Year - hoje.Year) * 12) + DataAlvo.Value.Month - hoje.Month;

        if (mesesRestantes <= 0)
        {
            return null;
        }

        var faltante = ValorAlvo - ValorAtual;

        return faltante <= 0 ? 0m : Math.Round(faltante / mesesRestantes, 2, MidpointRounding.AwayFromZero);
    }

    public void Cancelar()
    {
        ExcecaoDeDominio.Exigir(Status == StatusMetaFinanceira.EmAndamento, "Meta já encerrada.");
        Status = StatusMetaFinanceira.Cancelada;
    }
}
