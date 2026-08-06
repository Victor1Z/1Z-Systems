using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.cartao</c> — cartão de crédito. Entidade separada de <see cref="Conta"/> porque a
/// compra e o pagamento acontecem em momentos diferentes: a compra vira despesa na competência,
/// o pagamento da fatura vira <b>transferência</b> da conta para o cartão, nunca uma despesa nova
/// (senão o gasto é contado duas vezes).
/// </summary>
/// <remarks>
/// Fora do MVP — Etapa 3 do roadmap (D-016). Modelado agora porque a tabela entra na migration
/// inicial junto com o restante do schema.
/// </remarks>
public class Cartao : EntidadeBase, IPertenceAoUsuario
{
    private Cartao() { }

    public Guid UsuarioId { get; private set; }

    public string Nome { get; private set; } = null!;

    public string? Bandeira { get; private set; }

    public decimal Limite { get; private set; }

    /// <summary>Dia do mês em que a fatura fecha. Define em qual fatura cada compra cai.</summary>
    public int DiaFechamento { get; private set; }

    /// <summary>Dia do mês em que a fatura vence.</summary>
    public int DiaVencimento { get; private set; }

    /// <summary>Conta debitada no pagamento da fatura — a ponta de saída da transferência.</summary>
    public Guid ContaPagamentoId { get; private set; }

    public Conta ContaPagamento { get; private set; } = null!;

    public bool Ativo { get; private set; } = true;

    public static Cartao Criar(
        Guid usuarioId,
        string nome,
        string? bandeira,
        decimal limite,
        int diaFechamento,
        int diaVencimento,
        Guid contaPagamentoId)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nome), "O nome do cartão é obrigatório.");
        ExcecaoDeDominio.Exigir(limite >= 0, "O limite não pode ser negativo.");
        ExcecaoDeDominio.Exigir(diaFechamento is >= 1 and <= 31, "O dia de fechamento deve estar entre 1 e 31.");
        ExcecaoDeDominio.Exigir(diaVencimento is >= 1 and <= 31, "O dia de vencimento deve estar entre 1 e 31.");

        return new Cartao
        {
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            Bandeira = bandeira,
            Limite = limite,
            DiaFechamento = diaFechamento,
            DiaVencimento = diaVencimento,
            ContaPagamentoId = contaPagamentoId,
            Ativo = true,
        };
    }

    public void Inativar() => Ativo = false;

    public void Reativar() => Ativo = true;
}
