using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.conta</c> — onde o dinheiro efetivamente está.
/// </summary>
/// <remarks>
/// <b>Não existe campo <c>SaldoAtual</c></b> (D-018). O saldo é sempre calculado a partir de
/// <see cref="SaldoInicial"/> na <see cref="DataSaldoInicial"/> mais as transações liquidadas:
/// <code>
/// saldo atual = saldo inicial
///             + receitas recebidas − despesas pagas
///             + transferências recebidas − transferências enviadas
/// </code>
/// Persistir o saldo dessincroniza no primeiro lançamento retroativo. E saldo <b>atual</b> nunca
/// se mistura com saldo <b>projetado</b>: lançamentos apenas previstos não alteram o primeiro.
///
/// Sem campo <c>Moeda</c> — não há multimoeda no MVP (D-020).
/// </remarks>
public class Conta : EntidadeBase, IPertenceAoUsuario
{
    private Conta() { }

    public Guid UsuarioId { get; private set; }

    public string Nome { get; private set; } = null!;

    public TipoConta TipoConta { get; private set; }

    public string? Instituicao { get; private set; }

    /// <summary>Saldo conhecido na <see cref="DataSaldoInicial"/>. É o marco de onde o cálculo parte.</summary>
    public decimal SaldoInicial { get; private set; }

    /// <summary>Data de referência do saldo inicial — transações anteriores a ela não entram no cálculo.</summary>
    public DateOnly DataSaldoInicial { get; private set; }

    /// <summary>Conta de terceiro ou de uso operacional pode ficar fora do total de patrimônio.</summary>
    public bool ConsiderarNoPatrimonio { get; private set; } = true;

    public bool Ativa { get; private set; } = true;

    public static Conta Criar(
        Guid usuarioId,
        string nome,
        TipoConta tipoConta,
        string? instituicao,
        decimal saldoInicial,
        DateOnly dataSaldoInicial,
        bool considerarNoPatrimonio = true)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nome), "O nome da conta é obrigatório.");

        return new Conta
        {
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            TipoConta = tipoConta,
            Instituicao = instituicao,
            SaldoInicial = saldoInicial,
            DataSaldoInicial = dataSaldoInicial,
            ConsiderarNoPatrimonio = considerarNoPatrimonio,
            Ativa = true,
        };
    }

    public void Atualizar(
        string nome,
        TipoConta tipoConta,
        string? instituicao,
        decimal saldoInicial,
        DateOnly dataSaldoInicial,
        bool considerarNoPatrimonio)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nome), "O nome da conta é obrigatório.");

        Nome = nome.Trim();
        TipoConta = tipoConta;
        Instituicao = instituicao;
        SaldoInicial = saldoInicial;
        DataSaldoInicial = dataSaldoInicial;
        ConsiderarNoPatrimonio = considerarNoPatrimonio;
    }

    /// <summary>
    /// Inativa a conta. Não apaga: o histórico de transações continua íntegro e o saldo
    /// passado permanece calculável.
    /// </summary>
    public void Inativar() => Ativa = false;

    public void Reativar() => Ativa = true;
}
