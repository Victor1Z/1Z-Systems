using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.fatura</c> — ciclo mensal de um cartão. Agrupa as compras entre dois fechamentos.
/// </summary>
/// <remarks>
/// Não tem <c>UsuarioId</c> próprio: pertence ao usuário através do <see cref="Cartao"/>.
/// O filtro global de isolamento por usuário navega pela FK do cartão.
/// </remarks>
public class Fatura : EntidadeBase
{
    private Fatura() { }

    public Guid CartaoId { get; private set; }

    public Cartao Cartao { get; private set; } = null!;

    /// <summary>Primeiro dia do mês de referência — a coluna é <c>date</c>, não <c>varchar</c>.</summary>
    public DateOnly MesReferencia { get; private set; }

    public DateOnly DataFechamento { get; private set; }

    public DateOnly DataVencimento { get; private set; }

    /// <summary>Soma das transações alocadas na fatura. Recalculado a cada compra/estorno.</summary>
    public decimal ValorTotal { get; private set; }

    public StatusFatura Status { get; private set; }

    public DateOnly? DataPagamento { get; private set; }

    public static Fatura Abrir(Guid cartaoId, DateOnly mesReferencia, DateOnly dataFechamento, DateOnly dataVencimento)
    {
        ExcecaoDeDominio.Exigir(
            mesReferencia.Day == 1,
            "O mês de referência é sempre o primeiro dia do mês.");

        return new Fatura
        {
            CartaoId = cartaoId,
            MesReferencia = mesReferencia,
            DataFechamento = dataFechamento,
            DataVencimento = dataVencimento,
            ValorTotal = 0m,
            Status = StatusFatura.Aberta,
        };
    }

    public void AtualizarTotal(decimal total)
    {
        ExcecaoDeDominio.Exigir(
            Status is StatusFatura.Aberta or StatusFatura.Fechada,
            "Fatura paga não tem o total recalculado — um estorno posterior gera crédito na fatura seguinte.");

        ValorTotal = total;
    }

    public void Fechar()
    {
        ExcecaoDeDominio.Exigir(Status == StatusFatura.Aberta, "Só uma fatura aberta pode ser fechada.");
        Status = StatusFatura.Fechada;
    }

    /// <summary>
    /// Marca a fatura como paga. O movimento financeiro correspondente é um par de
    /// <see cref="Transacao"/> de transferência, criado pela camada de aplicação — esta entidade
    /// só registra o desfecho do ciclo.
    /// </summary>
    public void RegistrarPagamento(DateOnly dataPagamento)
    {
        ExcecaoDeDominio.Exigir(
            Status is StatusFatura.Fechada or StatusFatura.Atrasada,
            "Só uma fatura fechada ou atrasada pode ser paga.");

        Status = StatusFatura.Paga;
        DataPagamento = dataPagamento;
    }

    /// <summary>Aplicado pelo job diário quando o vencimento passa sem pagamento.</summary>
    public void MarcarComoAtrasada()
    {
        ExcecaoDeDominio.Exigir(Status == StatusFatura.Fechada, "Só fatura fechada e não paga fica atrasada.");
        Status = StatusFatura.Atrasada;
    }
}
