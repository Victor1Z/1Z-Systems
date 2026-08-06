using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.transacao</c> — a <b>ocorrência financeira</b>, entidade central do sistema (D-010).
/// </summary>
/// <remarks>
/// Recorrências e parcelamentos existem para criá-la e organizá-la; todo relatório consulta esta
/// tabela. Transferência também vive aqui, como par de linhas (D-017), o que faz o cálculo de
/// saldo varrer uma tabela só.
///
/// <b>Quatro datas distintas</b> (D-012), e confundi-las torna todo relatório ambíguo:
/// <list type="bullet">
///   <item><see cref="DataCompetencia"/> — a que período o lançamento pertence (energia de julho paga em agosto).</item>
///   <item><see cref="DataVencimento"/> — quando deve ser pago/recebido.</item>
///   <item><see cref="DataLiquidacao"/> — quando foi efetivamente pago/recebido. Só ela mexe no saldo atual.</item>
///   <item><see cref="DataCriacao"/> — quando o registro entrou no sistema.</item>
/// </list>
///
/// <b>Exclusividade conta/cartão:</b> exatamente um entre <see cref="ContaId"/> e
/// <see cref="CartaoId"/>, validado aqui e por <c>CHECK</c> no banco.
/// </remarks>
public class Transacao : EntidadeBase, IPertenceAoUsuario, IExclusaoLogica
{
    private readonly List<TransacaoAnexo> _anexos = [];

    private Transacao() { }

    public Guid UsuarioId { get; private set; }

    public Guid? ContaId { get; private set; }

    public Conta? Conta { get; private set; }

    public Guid? CartaoId { get; private set; }

    public Cartao? Cartao { get; private set; }

    /// <summary>Nulo nas pontas de transferência: mover dinheiro entre contas próprias não tem categoria.</summary>
    public Guid? CategoriaId { get; private set; }

    public Categoria? Categoria { get; private set; }

    /// <summary>Preenchido quando a ocorrência foi gerada por uma série recorrente.</summary>
    public Guid? RecorrenciaId { get; private set; }

    public Recorrencia? Recorrencia { get; private set; }

    /// <summary>Preenchido quando a transação é uma parcela.</summary>
    public Guid? ParcelamentoId { get; private set; }

    public Parcelamento? Parcelamento { get; private set; }

    /// <summary>
    /// Liga as duas pontas de uma transferência (D-017). Não é FK: é um agrupador que aponta
    /// para exatamente duas linhas desta mesma tabela, uma <c>TransferenciaSaida</c> e uma
    /// <c>TransferenciaEntrada</c>.
    /// </summary>
    public Guid? TransferenciaId { get; private set; }

    public TipoTransacao TipoTransacao { get; private set; }

    public string Descricao { get; private set; } = null!;

    /// <summary>Valor esperado. Em recorrência de valor variável, é a estimativa.</summary>
    public decimal ValorPrevisto { get; private set; }

    /// <summary>Valor efetivamente movimentado. Só existe após a liquidação.</summary>
    public decimal? ValorEfetivo { get; private set; }

    public DateOnly DataCompetencia { get; private set; }

    public DateOnly DataVencimento { get; private set; }

    public DateOnly? DataLiquidacao { get; private set; }

    public StatusTransacao Status { get; private set; }

    public FormaPagamento? FormaPagamento { get; private set; }

    /// <summary>Gasto que sustenta o padrão de vida básico. Dimensão independente de <see cref="Fixo"/>.</summary>
    public bool Essencial { get; private set; }

    /// <summary>
    /// Valor fixo (vs. variável). Dimensão <b>independente</b> de <see cref="Essencial"/> — as duas
    /// juntas respondem "quanto pode ser cortado numa emergência" (lacuna L-08, fechada em 2026-08-02).
    /// </summary>
    public bool Fixo { get; private set; }

    /// <summary>Permite excluir um lançamento atípico da apuração de orçamento sem apagá-lo.</summary>
    public bool EntraNoOrcamento { get; private set; } = true;

    public short? NumeroParcela { get; private set; }

    public short? TotalParcelas { get; private set; }

    /// <summary>Etiquetas livres. <c>text[]</c> nativo do Postgres, sem tabela N:N.</summary>
    public List<string> Tags { get; private set; } = [];

    public string? Observacao { get; private set; }

    // ── Exclusão lógica (D-015): registro financeiro nunca é apagado ───────────
    public bool Excluido { get; private set; }

    public DateTimeOffset? DataExclusao { get; private set; }

    public Guid? UsuarioResponsavelExclusaoId { get; private set; }

    public string? MotivoExclusao { get; private set; }

    public DateTimeOffset DataCriacao { get; private set; }

    public DateTimeOffset DataAtualizacao { get; private set; }

    /// <summary>Anexos via <c>core.arquivo</c> — o Finance não guarda o binário.</summary>
    public IReadOnlyCollection<TransacaoAnexo> Anexos => _anexos.AsReadOnly();

    /// <summary>Uma transferência não é receita nem despesa e sai de todo relatório de resultado.</summary>
    public bool EhTransferencia =>
        TipoTransacao is TipoTransacao.TransferenciaSaida or TipoTransacao.TransferenciaEntrada;

    /// <summary>Só transação liquidada altera o saldo atual — prevista altera apenas o projetado.</summary>
    public bool EstaLiquidada => Status is StatusTransacao.Paga or StatusTransacao.Recebida;

    /// <summary>Sinal do movimento no saldo da conta: entrada (+1) ou saída (−1).</summary>
    public int Sinal => TipoTransacao switch
    {
        TipoTransacao.Receita or TipoTransacao.TransferenciaEntrada => 1,
        _ => -1,
    };

    // ── Criação ───────────────────────────────────────────────────────────────

    public static Transacao Criar(
        Guid usuarioId,
        TipoTransacao tipoTransacao,
        string descricao,
        decimal valorPrevisto,
        DateOnly dataCompetencia,
        DateOnly dataVencimento,
        DateTimeOffset agora,
        Guid? contaId = null,
        Guid? cartaoId = null,
        Guid? categoriaId = null,
        FormaPagamento? formaPagamento = null,
        StatusTransacao status = StatusTransacao.Pendente,
        bool essencial = false,
        bool fixo = false,
        bool entraNoOrcamento = true,
        string? observacao = null,
        IEnumerable<string>? tags = null)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(descricao), "A descrição é obrigatória.");
        ExcecaoDeDominio.Exigir(valorPrevisto > 0, "O valor previsto deve ser maior que zero.");
        ExcecaoDeDominio.Exigir(
            contaId.HasValue ^ cartaoId.HasValue,
            "Informe exatamente uma origem: conta ou cartão, nunca os dois e nunca nenhum.");

        return new Transacao
        {
            UsuarioId = usuarioId,
            TipoTransacao = tipoTransacao,
            Descricao = descricao.Trim(),
            ValorPrevisto = valorPrevisto,
            DataCompetencia = dataCompetencia,
            DataVencimento = dataVencimento,
            ContaId = contaId,
            CartaoId = cartaoId,
            CategoriaId = categoriaId,
            FormaPagamento = formaPagamento,
            Status = status,
            Essencial = essencial,
            Fixo = fixo,
            EntraNoOrcamento = entraNoOrcamento,
            Observacao = observacao,
            Tags = tags?.ToList() ?? [],
            DataCriacao = agora,
            DataAtualizacao = agora,
        };
    }

    /// <summary>
    /// Cria as duas pontas de uma transferência. Devolvidas juntas de propósito: elas precisam
    /// ser persistidas na <b>mesma</b> transação de banco, ou o saldo de uma das contas fica errado.
    /// Pagamento de fatura usa exatamente este mecanismo (saída na conta, entrada no cartão).
    /// </summary>
    public static (Transacao Saida, Transacao Entrada) CriarParDeTransferencia(
        Guid usuarioId,
        Guid contaOrigemId,
        Guid contaDestinoId,
        decimal valor,
        string descricao,
        DateOnly dataCompetencia,
        DateOnly dataVencimento,
        DateTimeOffset agora,
        string? observacao = null)
    {
        ExcecaoDeDominio.Exigir(contaOrigemId != contaDestinoId, "A conta de origem e a de destino devem ser diferentes.");
        ExcecaoDeDominio.Exigir(valor > 0, "O valor da transferência deve ser maior que zero.");

        var transferenciaId = Guid.CreateVersion7();

        var saida = Criar(
            usuarioId, TipoTransacao.TransferenciaSaida, descricao, valor,
            dataCompetencia, dataVencimento, agora,
            contaId: contaOrigemId, entraNoOrcamento: false, observacao: observacao);

        var entrada = Criar(
            usuarioId, TipoTransacao.TransferenciaEntrada, descricao, valor,
            dataCompetencia, dataVencimento, agora,
            contaId: contaDestinoId, entraNoOrcamento: false, observacao: observacao);

        saida.TransferenciaId = transferenciaId;
        entrada.TransferenciaId = transferenciaId;

        return (saida, entrada);
    }

    /// <summary>Ocorrência materializada pelo motor de recorrência. Nasce <c>Prevista</c>.</summary>
    public static Transacao CriarOcorrenciaDeRecorrencia(
        Recorrencia recorrencia,
        DateOnly dataCompetencia,
        DateOnly dataVencimento,
        decimal valorPrevisto,
        DateTimeOffset agora)
    {
        var ocorrencia = Criar(
            recorrencia.UsuarioId,
            recorrencia.TipoTransacao,
            recorrencia.Descricao,
            valorPrevisto,
            dataCompetencia,
            dataVencimento,
            agora,
            contaId: recorrencia.ContaId,
            categoriaId: recorrencia.CategoriaId,
            formaPagamento: recorrencia.FormaPagamento,
            status: StatusTransacao.Prevista,
            fixo: !recorrencia.ValorVariavel);

        ocorrencia.RecorrenciaId = recorrencia.Id;

        return ocorrencia;
    }

    /// <summary>Parcela <c>numeroParcela</c>/<c>totalParcelas</c> de um parcelamento.</summary>
    public static Transacao CriarParcela(
        Parcelamento parcelamento,
        TipoTransacao tipoTransacao,
        short numeroParcela,
        decimal valorDaParcela,
        DateOnly dataCompetencia,
        DateOnly dataVencimento,
        DateTimeOffset agora,
        Guid? categoriaId = null,
        FormaPagamento? formaPagamento = null)
    {
        ExcecaoDeDominio.Exigir(
            numeroParcela >= 1 && numeroParcela <= parcelamento.QuantidadeParcelas,
            "O número da parcela está fora do intervalo do parcelamento.");

        var parcela = Criar(
            parcelamento.UsuarioId,
            tipoTransacao,
            $"{parcelamento.Descricao} {numeroParcela}/{parcelamento.QuantidadeParcelas}",
            valorDaParcela,
            dataCompetencia,
            dataVencimento,
            agora,
            contaId: parcelamento.ContaId,
            cartaoId: parcelamento.CartaoId,
            categoriaId: categoriaId,
            formaPagamento: formaPagamento,
            status: StatusTransacao.Prevista);

        parcela.ParcelamentoId = parcelamento.Id;
        parcela.NumeroParcela = numeroParcela;
        parcela.TotalParcelas = (short)parcelamento.QuantidadeParcelas;

        return parcela;
    }

    // ── Máquina de estados (D-019) ────────────────────────────────────────────

    /// <summary>
    /// <c>Prevista → Pendente</c>. Automático, executado pelo job diário na data de vencimento.
    /// </summary>
    public void TornarPendente(DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(
            Status == StatusTransacao.Prevista,
            "Só uma transação prevista passa a pendente por vencimento.");

        Status = StatusTransacao.Pendente;
        DataAtualizacao = agora;
    }

    /// <summary>
    /// <c>Pendente → Atrasada</c>. Status persistido por decisão explícita (D-008): é o mesmo job
    /// diário que faz a transição, e não um cálculo em tempo de consulta.
    /// </summary>
    public void MarcarComoAtrasada(DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(Status == StatusTransacao.Pendente, "Só uma transação pendente fica atrasada.");

        Status = StatusTransacao.Atrasada;
        DataAtualizacao = agora;
    }

    /// <summary>
    /// Liquida a transação: define data e valor efetivo e leva a <c>Paga</c> (despesa/saída) ou
    /// <c>Recebida</c> (receita/entrada). Não existe liquidação parcial (D-004) — é sempre o total.
    /// </summary>
    public void Liquidar(DateOnly dataLiquidacao, decimal valorEfetivo, DateTimeOffset agora, FormaPagamento? formaPagamento = null)
    {
        ExcecaoDeDominio.Exigir(
            Status is StatusTransacao.Pendente or StatusTransacao.Atrasada or StatusTransacao.Prevista,
            "Só uma transação prevista, pendente ou atrasada pode ser liquidada.");
        ExcecaoDeDominio.Exigir(valorEfetivo > 0, "O valor efetivo deve ser maior que zero.");

        DataLiquidacao = dataLiquidacao;
        ValorEfetivo = valorEfetivo;
        Status = Sinal > 0 ? StatusTransacao.Recebida : StatusTransacao.Paga;

        if (formaPagamento is not null)
        {
            FormaPagamento = formaPagamento;
        }

        DataAtualizacao = agora;
    }

    /// <summary>
    /// Estorno: <c>Paga</c>/<c>Recebida → Pendente</c>, limpando data e valor efetivo. Existe para
    /// corrigir uma liquidação feita por engano sem cancelar e recriar o lançamento.
    /// </summary>
    public void Estornar(DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(EstaLiquidada, "Só uma transação liquidada pode ser estornada.");

        DataLiquidacao = null;
        ValorEfetivo = null;
        Status = StatusTransacao.Pendente;
        DataAtualizacao = agora;
    }

    /// <summary>
    /// Cancela a transação. Qualquer status ativo pode ir para cá — inclusive liquidado.
    /// É também como se pula <b>uma</b> ocorrência de uma recorrência: cancela-se a ocorrência e
    /// a série continua ativa (D-019 fundiu o antigo status <c>Ignorada</c> aqui).
    /// </summary>
    /// <param name="motivo">
    /// Anexado à <see cref="Observacao"/>. Não vira campo próprio de propósito: <c>Cancelada</c>
    /// não é terminal (D-019), então o motivo precisa sobreviver à reabertura — e um
    /// <c>MotivoCancelamento</c> dedicado teria de ser limpo ali, perdendo o histórico.
    /// </param>
    public void Cancelar(DateTimeOffset agora, string? motivo = null)
    {
        ExcecaoDeDominio.Exigir(Status != StatusTransacao.Cancelada, "A transação já está cancelada.");

        Status = StatusTransacao.Cancelada;

        if (!string.IsNullOrWhiteSpace(motivo))
        {
            var registro = $"[cancelada em {agora:yyyy-MM-dd}] {motivo.Trim()}";

            Observacao = string.IsNullOrWhiteSpace(Observacao)
                ? registro
                : $"{Observacao}\n{registro}";
        }

        DataAtualizacao = agora;
    }

    /// <summary><c>Cancelada → Pendente</c>. Cancelada não é estado terminal (D-019).</summary>
    public void Reabrir(DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(Status == StatusTransacao.Cancelada, "Só uma transação cancelada pode ser reaberta.");

        Status = StatusTransacao.Pendente;
        DataLiquidacao = null;
        ValorEfetivo = null;
        DataAtualizacao = agora;
    }

    // ── Edição e exclusão ─────────────────────────────────────────────────────

    public void Atualizar(
        string descricao,
        decimal valorPrevisto,
        DateOnly dataCompetencia,
        DateOnly dataVencimento,
        Guid? categoriaId,
        FormaPagamento? formaPagamento,
        bool essencial,
        bool fixo,
        bool entraNoOrcamento,
        string? observacao,
        IEnumerable<string>? tags,
        DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(!Excluido, "Transação excluída não pode ser alterada.");
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(descricao), "A descrição é obrigatória.");
        ExcecaoDeDominio.Exigir(valorPrevisto > 0, "O valor previsto deve ser maior que zero.");

        Descricao = descricao.Trim();
        ValorPrevisto = valorPrevisto;
        DataCompetencia = dataCompetencia;
        DataVencimento = dataVencimento;
        CategoriaId = categoriaId;
        FormaPagamento = formaPagamento;
        Essencial = essencial;
        Fixo = fixo;
        EntraNoOrcamento = entraNoOrcamento;
        Observacao = observacao;
        Tags = tags?.ToList() ?? [];
        DataAtualizacao = agora;
    }

    /// <summary>
    /// Exclusão lógica (D-015). O registro permanece na tabela com o rastro completo de quem
    /// excluiu, quando e por quê; o filtro global do EF Core o esconde das consultas.
    /// </summary>
    public void ExcluirLogicamente(Guid usuarioResponsavelId, string? motivo, DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(!Excluido, "A transação já está excluída.");

        Excluido = true;
        DataExclusao = agora;
        UsuarioResponsavelExclusaoId = usuarioResponsavelId;
        MotivoExclusao = motivo;
        DataAtualizacao = agora;
    }

    public void Restaurar(DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(Excluido, "A transação não está excluída.");

        Excluido = false;
        DataExclusao = null;
        UsuarioResponsavelExclusaoId = null;
        MotivoExclusao = null;
        DataAtualizacao = agora;
    }
}
