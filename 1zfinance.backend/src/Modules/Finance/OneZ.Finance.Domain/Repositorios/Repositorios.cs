using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;

namespace OneZ.Finance.Domain.Repositorios;

/// <summary>
/// Contratos de persistência do Finance, declarados no <c>Domain</c> e implementados em
/// <c>OneZ.Finance.Infra.Data/Repositorios</c>. Ver a nota equivalente no módulo Core.
/// </summary>
public interface IRepositorioDeContas
{
    Task<IReadOnlyList<Conta>> ListarAsync(CancellationToken cancelamento = default);

    Task<Conta?> ObterAsync(Guid id, CancellationToken cancelamento = default);

    void Adicionar(Conta conta);

    /// <summary>Remoção física, reservada a cadastro sem nenhuma transação — ver <c>ServicoDeContas.ExcluirAsync</c>.</summary>
    void Remover(Conta conta);
}

public interface IRepositorioDeCategorias
{
    Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken cancelamento = default);

    Task<Categoria?> ObterAsync(Guid id, CancellationToken cancelamento = default);

    Task<bool> TemFilhasAsync(Guid id, CancellationToken cancelamento = default);

    void Adicionar(Categoria categoria);

    void Remover(Categoria categoria);
}

/// <summary>
/// Filtro da listagem de transações. Espelha <c>FiltrosTransacao</c> do frontend.
/// </summary>
/// <remarks>
/// <c>Texto</c> casa em <c>descricao</c> sem diferenciar maiúsculas. <c>SomenteRecorrentes</c>
/// filtra por <c>recorrencia_id</c> preenchido.
/// </remarks>
public sealed record FiltroDeTransacoes
{
    public DateOnly? DataInicio { get; init; }
    public DateOnly? DataFim { get; init; }
    public TipoTransacao? TipoTransacao { get; init; }
    public StatusTransacao? Status { get; init; }
    public Guid? CategoriaId { get; init; }
    public Guid? ContaId { get; init; }
    public bool? SomenteRecorrentes { get; init; }
    public string? Texto { get; init; }
    public int Pagina { get; init; } = 1;
    public int TamanhoPagina { get; init; } = 25;
}

/// <param name="Itens">A página pedida, já ordenada por vencimento.</param>
public sealed record PaginaDeTransacoes(IReadOnlyList<Transacao> Itens, int Pagina, int TamanhoPagina, int Total);

public interface IRepositorioDeTransacoes
{
    /// <summary>Listagem paginada com <c>Conta</c> e <c>Categoria</c> carregadas — a tabela mostra os nomes das duas.</summary>
    Task<PaginaDeTransacoes> ListarAsync(FiltroDeTransacoes filtro, CancellationToken cancelamento = default);

    Task<Transacao?> ObterAsync(Guid id, CancellationToken cancelamento = default);

    /// <summary>Datas de competência já materializadas de uma série — base da idempotência do gerador (D-003).</summary>
    Task<IReadOnlySet<DateOnly>> ObterCompetenciasDaRecorrenciaAsync(Guid recorrenciaId, CancellationToken cancelamento = default);

    /// <summary>Ocorrências ainda não liquidadas de uma série, para os escopos <c>estaEProximas</c> e <c>todaSerie</c> (L-10).</summary>
    Task<IReadOnlyList<Transacao>> ListarNaoLiquidadasDaRecorrenciaAsync(
        Guid recorrenciaId,
        DateOnly? aPartirDe,
        CancellationToken cancelamento = default);

    Task<bool> ExisteComContaAsync(Guid contaId, CancellationToken cancelamento = default);

    Task<bool> ExisteComCategoriaAsync(Guid categoriaId, CancellationToken cancelamento = default);

    void Adicionar(Transacao transacao);

    void AdicionarVarias(IEnumerable<Transacao> transacoes);
}

public interface IRepositorioDeRecorrencias
{
    Task<IReadOnlyList<Recorrencia>> ListarAsync(CancellationToken cancelamento = default);

    Task<Recorrencia?> ObterAsync(Guid id, CancellationToken cancelamento = default);

    /// <summary>Com as exceções carregadas — o gerador precisa delas para pular e alterar ocorrências.</summary>
    Task<Recorrencia?> ObterComExcecoesAsync(Guid id, CancellationToken cancelamento = default);

    void Adicionar(Recorrencia recorrencia);

    void Remover(Recorrencia recorrencia);
}

public interface IRepositorioDeParcelamentos
{
    /// <summary>Cada parcelamento com a contagem de parcelas já liquidadas.</summary>
    Task<IReadOnlyList<(Parcelamento Parcelamento, int ParcelasPagas)>> ListarComProgressoAsync(
        CancellationToken cancelamento = default);
}

public interface IUnidadeDeTrabalhoFinance
{
    Task SalvarAsync(CancellationToken cancelamento = default);
}

/// <summary>Lotes de importação de extrato e os seus itens.</summary>
public interface IRepositorioDeImportacoes
{
    /// <summary>Histórico do usuário, mais recente primeiro. Sem os itens — a lista só mostra o resumo do lote.</summary>
    Task<IReadOnlyList<ImportacaoDeExtrato>> ListarAsync(CancellationToken cancelamento = default);

    /// <summary>
    /// Um lote com <b>todos</b> os itens carregados. É o que a tela de prévia consome, e é a
    /// única consulta desta funcionalidade que traz coleção grande de propósito.
    /// </summary>
    Task<ImportacaoDeExtrato?> ObterComItensAsync(Guid id, CancellationToken cancelamento = default);

    /// <summary>
    /// <c>FITID</c>s desta conta que já viraram transação, restrito aos do arquivo.
    /// </summary>
    /// <remarks>
    /// É o passo 3 do fluxo obrigatório ("identificar possíveis duplicidades"), consultado em uma
    /// query só em vez de uma por linha. Precisa enxergar transação <b>excluída logicamente</b>:
    /// o <c>FITID</c> dela continua ocupando o índice único, e ignorá-la faria a confirmação
    /// falhar no banco depois de a prévia ter dito que estava tudo certo.
    /// </remarks>
    Task<IReadOnlySet<string>> ObterIdentificadoresJaImportadosAsync(
        Guid contaId,
        IReadOnlyCollection<string> identificadores,
        CancellationToken cancelamento = default);

    /// <summary>Lote pendente do mesmo arquivo (mesmo hash) nesta conta, se houver.</summary>
    Task<ImportacaoDeExtrato?> ObterPendentePorHashAsync(
        Guid contaId,
        string hashDoArquivo,
        CancellationToken cancelamento = default);

    void Adicionar(ImportacaoDeExtrato importacao);
}

/// <summary>Regras de <c>MEMO</c> — as globais do sistema e as do usuário autenticado.</summary>
public interface IRepositorioDeRegrasDeImportacao
{
    /// <summary>
    /// Regras aplicáveis ao usuário: as dele <b>mais</b> as globais. É o conjunto que alimenta o
    /// <c>ClassificadorDeImportacao</c>.
    /// </summary>
    Task<IReadOnlyList<RegraDeImportacao>> ListarAplicaveisAsync(CancellationToken cancelamento = default);

    /// <summary>Só as do usuário — o que a tela de regras permite editar.</summary>
    Task<IReadOnlyList<RegraDeImportacao>> ListarDoUsuarioAsync(CancellationToken cancelamento = default);

    Task<RegraDeImportacao?> ObterDoUsuarioAsync(Guid id, CancellationToken cancelamento = default);

    /// <summary>Impede que o usuário cadastre o mesmo padrão duas vezes.</summary>
    Task<bool> ExisteDoUsuarioAsync(
        string padraoNormalizado,
        TipoCorrespondencia tipoCorrespondencia,
        Guid? ignorandoId,
        CancellationToken cancelamento = default);

    void Adicionar(RegraDeImportacao regra);

    void Remover(RegraDeImportacao regra);
}
