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
