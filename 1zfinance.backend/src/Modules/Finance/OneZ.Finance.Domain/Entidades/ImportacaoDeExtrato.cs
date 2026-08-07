using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.importacao_de_extrato</c> — o <b>lote</b> de uma importação de extrato bancário.
/// </summary>
/// <remarks>
/// Existe porque o fluxo obrigatório de [[05 - Modelo de Dados]] tem cinco passos e o quinto é
/// "solicitar confirmação antes de salvar": entre ler o arquivo e gravar as transações há uma
/// revisão humana. O lote é o que sobrevive a esse intervalo — sem ele, confirmar exigiria
/// reenviar o arquivo e reprocessá-lo, e a prévia deixaria de ser conferível.
///
/// Enquanto o lote está <see cref="StatusImportacao.Pendente"/> <b>nada</b> existe em
/// <c>finance.transacao</c>. A gravação acontece de uma vez em <see cref="Confirmar"/>, e o
/// vínculo item → transação fica registrado para o lançamento ser rastreável até a linha do
/// extrato que o originou.
///
/// O lote também é o que dá sentido à deduplicação do Campo 7: a chave é
/// <c>ContaId + FITID</c>, e é a <see cref="ContaId"/> daqui que fecha o par.
/// </remarks>
public class ImportacaoDeExtrato : EntidadeBase, IPertenceAoUsuario
{
    private readonly List<ItemDeImportacao> _itens = [];

    private ImportacaoDeExtrato() { }

    public Guid UsuarioId { get; private set; }

    /// <summary>
    /// Conta destino do extrato, escolhida <b>explicitamente</b> pelo usuário. O
    /// <c>ACCTID</c>/<c>BANKID</c> do arquivo nunca cria conta sozinho (Campo 7): criar conta a
    /// partir de arquivo produziria duplicatas silenciosas a cada banco novo.
    /// </summary>
    public Guid ContaId { get; private set; }

    public Conta? Conta { get; private set; }

    public string NomeDoArquivo { get; private set; } = null!;

    /// <summary>
    /// SHA-256 do conteúdo. Serve para avisar que <b>este mesmo arquivo</b> já foi importado —
    /// aviso, não bloqueio: quem garante que nada duplica é o índice único de <c>FITID</c>.
    /// </summary>
    public string HashDoArquivo { get; private set; } = null!;

    public FormatoDeExtrato Formato { get; private set; }

    /// <summary><c>ORG</c> do cabeçalho ("NU PAGAMENTOS S.A.").</summary>
    public string? InstituicaoOrigem { get; private set; }

    /// <summary><c>FID</c> do cabeçalho (260 para o Nubank). Com o <c>ORG</c>, roteia para o parser certo.</summary>
    public string? IdentificadorDaInstituicao { get; private set; }

    /// <summary><c>ACCTID</c> — a conta <b>no banco</b>. Guardado para conferência, nunca para criar conta.</summary>
    public string? ContaNoBanco { get; private set; }

    public DateOnly PeriodoInicio { get; private set; }

    public DateOnly PeriodoFim { get; private set; }

    /// <summary><c>LEDGERBAL</c> — o saldo que o banco afirma. É com ele que o saldo calculado deve fechar.</summary>
    public decimal? SaldoInformado { get; private set; }

    public StatusImportacao Status { get; private set; } = StatusImportacao.Pendente;

    /// <summary>Quantas linhas o arquivo trazia. Não muda depois da leitura.</summary>
    public int QuantidadeLida { get; private set; }

    /// <summary>Quantas viraram transação. Só é preenchida na confirmação.</summary>
    public int QuantidadeImportada { get; private set; }

    public DateTimeOffset DataCriacao { get; private set; }

    public DateTimeOffset? DataConfirmacao { get; private set; }

    public IReadOnlyCollection<ItemDeImportacao> Itens => _itens.AsReadOnly();

    public static ImportacaoDeExtrato Criar(
        Guid usuarioId,
        Guid contaId,
        string nomeDoArquivo,
        string hashDoArquivo,
        FormatoDeExtrato formato,
        string? instituicaoOrigem,
        string? identificadorDaInstituicao,
        string? contaNoBanco,
        DateOnly periodoInicio,
        DateOnly periodoFim,
        decimal? saldoInformado,
        DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nomeDoArquivo), "O nome do arquivo é obrigatório.");
        ExcecaoDeDominio.Exigir(periodoInicio <= periodoFim, "O período do extrato está invertido.");

        return new ImportacaoDeExtrato
        {
            UsuarioId = usuarioId,
            ContaId = contaId,
            NomeDoArquivo = nomeDoArquivo.Trim(),
            HashDoArquivo = hashDoArquivo,
            Formato = formato,
            InstituicaoOrigem = instituicaoOrigem,
            IdentificadorDaInstituicao = identificadorDaInstituicao,
            ContaNoBanco = contaNoBanco,
            PeriodoInicio = periodoInicio,
            PeriodoFim = periodoFim,
            SaldoInformado = saldoInformado,
            Status = StatusImportacao.Pendente,
            DataCriacao = agora,
        };
    }

    public void AdicionarItem(ItemDeImportacao item)
    {
        ExigirPendente();

        _itens.Add(item);
        QuantidadeLida = _itens.Count;
    }

    /// <summary>
    /// Fecha o lote depois de as transações terem sido criadas. O número vem de quem gravou —
    /// esta entidade não conta itens "prontos", porque prontos e efetivamente gravados podem
    /// divergir (uma conta inativada entre a prévia e a confirmação, por exemplo).
    /// </summary>
    public void Confirmar(int quantidadeImportada, DateTimeOffset agora)
    {
        ExigirPendente();

        Status = StatusImportacao.Confirmado;
        QuantidadeImportada = quantidadeImportada;
        DataConfirmacao = agora;
    }

    /// <summary>
    /// Descarta o lote sem gravar nada. Continua no histórico de propósito: saber que um extrato
    /// foi lido e recusado é informação, e apagá-lo faria o mesmo arquivo parecer inédito depois.
    /// </summary>
    public void Descartar(DateTimeOffset agora)
    {
        ExigirPendente();

        Status = StatusImportacao.Descartado;
        DataConfirmacao = agora;
    }

    private void ExigirPendente() =>
        ExcecaoDeDominio.Exigir(
            Status == StatusImportacao.Pendente,
            "Esta importação já foi concluída e não aceita mais alterações.");
}
