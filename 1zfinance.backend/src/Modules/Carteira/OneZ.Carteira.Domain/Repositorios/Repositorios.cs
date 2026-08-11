using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Enums;

namespace OneZ.Carteira.Domain.Repositorios;

/// <summary>
/// Contratos de persistência do 1Z Carteira, declarados no <c>Domain</c> e implementados em
/// <c>OneZ.Carteira.Infra.Data/Repositorios</c>. Ver a nota equivalente no módulo Finance.
/// </summary>
public interface IRepositorioDeCarteiras
{
    /// <summary>Carteiras do usuário, ativas primeiro. É o que alimenta o seletor de carteira.</summary>
    Task<IReadOnlyList<CarteiraDeInvestimentos>> ListarAsync(CancellationToken cancelamento = default);

    Task<CarteiraDeInvestimentos?> ObterAsync(Guid id, CancellationToken cancelamento = default);

    /// <summary>Com as metas de alocação carregadas — o dashboard precisa delas para o indicador "Comprar?".</summary>
    Task<CarteiraDeInvestimentos?> ObterComAlocacoesAsync(Guid id, CancellationToken cancelamento = default);

    Task<bool> ExisteAsync(Guid id, CancellationToken cancelamento = default);

    void Adicionar(CarteiraDeInvestimentos carteira);

    /// <summary>Remoção física, reservada a carteira sem nenhuma movimentação — ver <c>ServicoDeCarteiras.ExcluirAsync</c>.</summary>
    void Remover(CarteiraDeInvestimentos carteira);
}

public interface IRepositorioDeAtivos
{
    Task<IReadOnlyList<Ativo>> ListarDaCarteiraAsync(Guid carteiraId, CancellationToken cancelamento = default);

    Task<Ativo?> ObterAsync(Guid id, CancellationToken cancelamento = default);

    /// <summary>
    /// Um papel só existe uma vez por carteira. É esta consulta que sustenta o cadastro
    /// implícito: lançar a segunda compra de PETR4 reaproveita o ativo em vez de duplicá-lo.
    /// </summary>
    Task<Ativo?> ObterPorCodigoAsync(Guid carteiraId, string codigo, CancellationToken cancelamento = default);

    void Adicionar(Ativo ativo);

    void Remover(Ativo ativo);
}

/// <summary>Filtro da listagem de movimentações. Espelha <c>FiltrosMovimentacao</c> do frontend.</summary>
public sealed record FiltroDeMovimentacoes
{
    public Guid CarteiraId { get; init; }
    public Guid? AtivoId { get; init; }
    public TipoAtivo? TipoAtivo { get; init; }
    public TipoMovimentacao? Tipo { get; init; }
    public DateOnly? DataInicio { get; init; }
    public DateOnly? DataFim { get; init; }
    public string? Texto { get; init; }
    public int Pagina { get; init; } = 1;
    public int TamanhoPagina { get; init; } = 25;
}

/// <param name="Itens">A página pedida, mais recente primeiro.</param>
public sealed record PaginaDeMovimentacoes(
    IReadOnlyList<Movimentacao> Itens,
    int Pagina,
    int TamanhoPagina,
    int Total);

public interface IRepositorioDeMovimentacoes
{
    /// <summary>Listagem paginada com o <c>Ativo</c> carregado — a tabela mostra código e tipo do papel.</summary>
    Task<PaginaDeMovimentacoes> ListarAsync(FiltroDeMovimentacoes filtro, CancellationToken cancelamento = default);

    /// <summary>
    /// <b>Todo</b> o histórico da carteira, com o ativo carregado. É o insumo do consolidado e da
    /// curva de evolução: preço médio pelo custo médio depende da sequência completa, e uma
    /// página dela daria um número errado.
    /// </summary>
    Task<IReadOnlyList<Movimentacao>> ListarDaCarteiraAsync(
        Guid carteiraId,
        CancellationToken cancelamento = default);

    Task<IReadOnlyList<Movimentacao>> ListarDoAtivoAsync(Guid ativoId, CancellationToken cancelamento = default);

    Task<Movimentacao?> ObterAsync(Guid id, CancellationToken cancelamento = default);

    Task<bool> ExisteNaCarteiraAsync(Guid carteiraId, CancellationToken cancelamento = default);

    Task<bool> ExisteComAtivoAsync(Guid ativoId, CancellationToken cancelamento = default);

    void Adicionar(Movimentacao movimentacao);

    void Remover(Movimentacao movimentacao);
}

public interface IRepositorioDeAlocacoesIdeais
{
    Task<IReadOnlyList<AlocacaoIdeal>> ListarDaCarteiraAsync(Guid carteiraId, CancellationToken cancelamento = default);

    Task<AlocacaoIdeal?> ObterPorTipoAsync(Guid carteiraId, TipoAtivo tipoAtivo, CancellationToken cancelamento = default);

    void Adicionar(AlocacaoIdeal alocacao);

    void Remover(AlocacaoIdeal alocacao);
}

public interface IUnidadeDeTrabalhoCarteira
{
    Task SalvarAsync(CancellationToken cancelamento = default);
}
