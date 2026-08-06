using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.parcelamento</c> — compra ou receita dividida em número <b>determinado</b> de
/// parcelas. Agrupa as <see cref="Transacao"/> de cada parcela (<c>1/6</c>, <c>2/6</c>, …).
/// </summary>
/// <remarks>
/// Conceito genérico, não exclusivo de cartão: existe parcelamento em boleto e em débito em conta.
/// Por isso <see cref="ContaId"/> e <see cref="CartaoId"/> são ambos nuláveis, com a <b>mesma
/// regra de exclusividade mútua</b> da <see cref="Transacao"/> — exatamente um dos dois preenchido,
/// garantido por <c>CHECK (num_nonnulls(conta_id, cartao_id) = 1)</c>.
/// </remarks>
public class Parcelamento : EntidadeBase, IPertenceAoUsuario
{
    private readonly List<Transacao> _parcelas = [];

    private Parcelamento() { }

    public Guid UsuarioId { get; private set; }

    public string Descricao { get; private set; } = null!;

    public decimal ValorTotal { get; private set; }

    public int QuantidadeParcelas { get; private set; }

    public DateOnly DataPrimeiraParcela { get; private set; }

    /// <summary>Intervalo entre parcelas. Quase sempre 1 (mensal).</summary>
    public int IntervaloMeses { get; private set; } = 1;

    public Guid? ContaId { get; private set; }

    public Conta? Conta { get; private set; }

    public Guid? CartaoId { get; private set; }

    public Cartao? Cartao { get; private set; }

    public StatusParcelamento Status { get; private set; }

    public IReadOnlyCollection<Transacao> Parcelas => _parcelas.AsReadOnly();

    public static Parcelamento Criar(
        Guid usuarioId,
        string descricao,
        decimal valorTotal,
        int quantidadeParcelas,
        DateOnly dataPrimeiraParcela,
        Guid? contaId,
        Guid? cartaoId,
        int intervaloMeses = 1)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(descricao), "A descrição é obrigatória.");
        ExcecaoDeDominio.Exigir(valorTotal > 0, "O valor total deve ser maior que zero.");
        ExcecaoDeDominio.Exigir(quantidadeParcelas > 0, "A quantidade de parcelas deve ser maior que zero.");
        ExcecaoDeDominio.Exigir(intervaloMeses > 0, "O intervalo entre parcelas deve ser maior que zero.");
        ExcecaoDeDominio.Exigir(
            contaId.HasValue ^ cartaoId.HasValue,
            "Informe exatamente uma origem: conta ou cartão, nunca os dois e nunca nenhum.");

        return new Parcelamento
        {
            UsuarioId = usuarioId,
            Descricao = descricao.Trim(),
            ValorTotal = valorTotal,
            QuantidadeParcelas = quantidadeParcelas,
            DataPrimeiraParcela = dataPrimeiraParcela,
            IntervaloMeses = intervaloMeses,
            ContaId = contaId,
            CartaoId = cartaoId,
            Status = StatusParcelamento.EmAndamento,
        };
    }

    /// <summary>
    /// Divide o total em parcelas fechando a diferença de arredondamento na <b>última</b>.
    /// R$ 1.000 em 3× vira 333,33 + 333,33 + 333,34 — a soma das parcelas bate com o total,
    /// que é o que o extrato do banco vai mostrar.
    /// </summary>
    public IReadOnlyList<decimal> CalcularValoresDasParcelas()
    {
        var valorBase = Math.Round(ValorTotal / QuantidadeParcelas, 2, MidpointRounding.ToZero);
        var valores = new decimal[QuantidadeParcelas];

        for (var i = 0; i < QuantidadeParcelas - 1; i++)
        {
            valores[i] = valorBase;
        }

        valores[QuantidadeParcelas - 1] = ValorTotal - (valorBase * (QuantidadeParcelas - 1));

        return valores;
    }

    /// <summary>Chamado quando a última parcela é liquidada.</summary>
    public void Concluir()
    {
        ExcecaoDeDominio.Exigir(Status == StatusParcelamento.EmAndamento, "Parcelamento já encerrado.");
        Status = StatusParcelamento.Concluido;
    }

    public void Cancelar()
    {
        ExcecaoDeDominio.Exigir(Status == StatusParcelamento.EmAndamento, "Parcelamento já encerrado.");
        Status = StatusParcelamento.Cancelado;
    }
}
