using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Servicos;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.item_de_importacao</c> — uma linha (<c>STMTTRN</c>) do extrato dentro do lote,
/// com a classificação sugerida e o ajuste que o usuário fizer na prévia.
/// </summary>
/// <remarks>
/// <b>O valor é sempre positivo aqui.</b> A direção do dinheiro não vive no sinal, e sim em
/// <see cref="EhCredito"/> — o mesmo desenho de <c>Transacao.ValorPrevisto</c> + <c>TipoTransacao</c>,
/// que tem <c>CHECK (valor_previsto > 0)</c> no banco. Guardar valor negativo aqui exigiria uma
/// conversão de sinal na gravação, que é exatamente onde erro de dinheiro se esconde.
///
/// <b>Direção é fato, classificação é opinião.</b> <see cref="EhCredito"/> vem do banco e não se
/// altera; o usuário pode mudar despesa ↔ transferência (ambas saídas) mas nunca transformar um
/// débito em receita. É o que impede a prévia de produzir um lançamento que contradiz o extrato.
/// </remarks>
public class ItemDeImportacao : EntidadeBase
{
    private ItemDeImportacao() { }

    public Guid ImportacaoId { get; private set; }

    public ImportacaoDeExtrato? Importacao { get; private set; }

    /// <summary>
    /// <c>FITID</c> — identificador único da transação no banco emissor. Com a conta do lote,
    /// forma a chave de deduplicação <c>ContaId + FITID</c> do Campo 7.
    /// </summary>
    public string IdentificadorExterno { get; private set; } = null!;

    /// <summary>Ordem original no arquivo. Preserva a leitura do extrato na tela de prévia.</summary>
    public int Ordem { get; private set; }

    /// <summary><c>DTPOSTED</c> — quando o banco lançou. Vira competência, vencimento e liquidação.</summary>
    public DateOnly DataMovimento { get; private set; }

    /// <summary>Módulo de <c>TRNAMT</c>. Sempre maior que zero — ver a nota da classe.</summary>
    public decimal Valor { get; private set; }

    /// <summary>Direção informada pelo banco (<c>TRNAMT</c> ≥ 0 / <c>TRNTYPE = CREDIT</c>). Imutável.</summary>
    public bool EhCredito { get; private set; }

    /// <summary><c>TRNTYPE</c> cru, para diagnóstico quando um banco novo trouxer valor inesperado.</summary>
    public string? TipoOriginal { get; private set; }

    /// <summary><c>MEMO</c> original, como o banco escreveu. É o que a prévia mostra.</summary>
    public string Memo { get; private set; } = null!;

    /// <summary>
    /// <see cref="Memo"/> em forma canônica. Persistido, e não recalculado a cada consulta, para
    /// o casamento de regras na confirmação usar exatamente o texto que a prévia usou.
    /// </summary>
    public string MemoNormalizado { get; private set; } = null!;

    public ClassificacaoDeImportacao Classificacao { get; private set; }

    public Guid? CategoriaId { get; private set; }

    public Categoria? Categoria { get; private set; }

    /// <summary>
    /// A outra ponta da transferência (D-017). O extrato só mostra um lado: em débito esta é a
    /// conta de <b>destino</b>, em crédito é a de <b>origem</b> — daí "contrapartida" e não "destino".
    /// </summary>
    public Guid? ContaContrapartidaId { get; private set; }

    public Conta? ContaContrapartida { get; private set; }

    public SituacaoDoItem Situacao { get; private set; } = SituacaoDoItem.Pronto;

    /// <summary>Regra que produziu a sugestão. Guardada para a prévia poder explicar o "por quê".</summary>
    public Guid? RegraAplicadaId { get; private set; }

    /// <summary>Transação gerada na confirmação. Nulo enquanto o lote não foi confirmado.</summary>
    public Guid? TransacaoId { get; private set; }

    /// <summary>Ponta oposta da transferência, quando houver. Nulo fora desse caso.</summary>
    public Guid? TransacaoContrapartidaId { get; private set; }

    /// <summary>
    /// Tipo final do lançamento, combinando a classificação com a direção do banco. É a tradução
    /// do vocabulário do extrato para o do domínio.
    /// </summary>
    public TipoTransacao TipoTransacao => Classificacao switch
    {
        ClassificacaoDeImportacao.TransferenciaInterna => EhCredito
            ? TipoTransacao.TransferenciaEntrada
            : TipoTransacao.TransferenciaSaida,
        _ => EhCredito ? TipoTransacao.Receita : TipoTransacao.Despesa,
    };

    public bool EhTransferencia => Classificacao == ClassificacaoDeImportacao.TransferenciaInterna;

    /// <summary>Só o que está <c>Pronto</c> vira transação — duplicado, ignorado e pendente de conta ficam de fora.</summary>
    public bool PodeSerImportado => Situacao == SituacaoDoItem.Pronto;

    public static ItemDeImportacao Criar(
        string identificadorExterno,
        int ordem,
        DateOnly dataMovimento,
        decimal valorComSinal,
        string? tipoOriginal,
        string memo)
    {
        ExcecaoDeDominio.Exigir(
            !string.IsNullOrWhiteSpace(identificadorExterno),
            "A transação do extrato veio sem FITID e não pode ser deduplicada.");
        ExcecaoDeDominio.Exigir(valorComSinal != 0, "Transação de valor zero não é lançamento.");

        var memoLimpo = string.IsNullOrWhiteSpace(memo) ? "Sem descrição" : memo.Trim();

        return new ItemDeImportacao
        {
            IdentificadorExterno = identificadorExterno.Trim(),
            Ordem = ordem,
            DataMovimento = dataMovimento,
            Valor = Math.Abs(valorComSinal),
            EhCredito = valorComSinal > 0,
            TipoOriginal = tipoOriginal,
            Memo = memoLimpo,
            MemoNormalizado = NormalizadorDeTexto.Normalizar(memoLimpo),
            // Sem regra casada, a direção do banco é a única informação disponível: crédito é
            // receita, débito é despesa (Campo 7). Regra e usuário refinam depois.
            Classificacao = valorComSinal > 0
                ? ClassificacaoDeImportacao.Receita
                : ClassificacaoDeImportacao.Despesa,
            Situacao = SituacaoDoItem.Pronto,
        };
    }

    /// <summary>Aplica o resultado do motor de regras. Chamado uma vez, na leitura do arquivo.</summary>
    public void AplicarSugestao(ClassificacaoDeImportacao classificacao, Guid? categoriaId, Guid? regraAplicadaId)
    {
        Classificacao = classificacao;
        RegraAplicadaId = regraAplicadaId;

        // Transferência não tem categoria (D-011): a regra pode ter sugerido uma antes de o
        // usuário reclassificar a linha, e mantê-la faria o CHECK do banco rejeitar o lote inteiro.
        CategoriaId = classificacao == ClassificacaoDeImportacao.TransferenciaInterna ? null : categoriaId;

        AtualizarSituacaoDeTransferencia();
    }

    /// <summary>
    /// Marca a linha como já existente na conta (mesmo <c>FITID</c>). Entra na prévia visível mas
    /// desmarcada — esconder a duplicata faria o usuário achar que o extrato veio incompleto.
    /// </summary>
    public void MarcarComoDuplicado() => Situacao = SituacaoDoItem.Duplicado;

    /// <summary>Ajuste feito pelo usuário na tela de prévia.</summary>
    /// <remarks>
    /// A direção (<see cref="EhCredito"/>) não é parâmetro: ela é fato do extrato. O que o
    /// usuário decide é a <b>natureza</b> do lançamento e onde ele é classificado.
    /// </remarks>
    public void Ajustar(
        ClassificacaoDeImportacao classificacao,
        Guid? categoriaId,
        Guid? contaContrapartidaId)
    {
        ExcecaoDeDominio.Exigir(
            Situacao != SituacaoDoItem.Importado,
            "Este item já virou transação e não pode ser alterado.");

        Classificacao = classificacao;

        if (classificacao == ClassificacaoDeImportacao.TransferenciaInterna)
        {
            CategoriaId = null;
            ContaContrapartidaId = contaContrapartidaId;
        }
        else
        {
            CategoriaId = categoriaId;
            ContaContrapartidaId = null;
        }

        // Duplicado é fato do banco de dados, não escolha: reclassificar não o desfaz.
        if (Situacao is SituacaoDoItem.Pronto or SituacaoDoItem.RequerContaDestino or SituacaoDoItem.Ignorado)
        {
            Situacao = SituacaoDoItem.Pronto;
            AtualizarSituacaoDeTransferencia();
        }
    }

    /// <summary>Tira a linha desta importação sem apagá-la — o motivo da exclusão fica visível na prévia.</summary>
    public void Ignorar()
    {
        ExcecaoDeDominio.Exigir(
            Situacao != SituacaoDoItem.Importado,
            "Este item já virou transação e não pode ser ignorado.");

        Situacao = SituacaoDoItem.Ignorado;
    }

    /// <summary>Fecha o vínculo item → transação na confirmação do lote.</summary>
    /// <param name="transacaoContrapartidaId">A outra ponta do par do D-017, em transferência.</param>
    public void MarcarComoImportado(Guid transacaoId, Guid? transacaoContrapartidaId = null)
    {
        TransacaoId = transacaoId;
        TransacaoContrapartidaId = transacaoContrapartidaId;
        Situacao = SituacaoDoItem.Importado;
    }

    /// <summary>
    /// Transferência sem contrapartida escolhida não pode ser gravada: no D-017 ela é um
    /// <b>par</b> de linhas, e só existe uma ponta no extrato. Importá-la como despesa por
    /// omissão é justamente o que o Campo 7 proíbe.
    /// </summary>
    private void AtualizarSituacaoDeTransferencia()
    {
        if (Situacao is SituacaoDoItem.Duplicado or SituacaoDoItem.Importado or SituacaoDoItem.Ignorado)
        {
            return;
        }

        Situacao = EhTransferencia && ContaContrapartidaId is null
            ? SituacaoDoItem.RequerContaDestino
            : SituacaoDoItem.Pronto;
    }
}
