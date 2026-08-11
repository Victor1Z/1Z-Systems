using Microsoft.EntityFrameworkCore;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Enums;
using OneZ.Carteira.Domain.Repositorios;
using OneZ.Carteira.Infra.Data.Persistencia;

namespace OneZ.Carteira.Infra.Data.Repositorios;

/// <summary>
/// Implementações dos contratos de <c>OneZ.Carteira.Domain/Repositorios</c>.
/// </summary>
/// <remarks>
/// Nenhuma destas consultas filtra por usuário: quem faz isso é o filtro global do
/// <see cref="CarteiraDbContext"/>, aplicado no modelo e seguindo a cadeia
/// <c>ativo → carteira → usuário</c>. Buscar por id alheio devolve <c>null</c> mesmo com o
/// <c>Where</c> esquecido.
/// </remarks>
public sealed class RepositorioDeCarteiras(CarteiraDbContext contexto) : IRepositorioDeCarteiras
{
    public async Task<IReadOnlyList<CarteiraDeInvestimentos>> ListarAsync(
        CancellationToken cancelamento = default) =>
        await contexto.Carteiras
            .OrderByDescending(carteira => carteira.Ativa)
            .ThenBy(carteira => carteira.Nome)
            .ToListAsync(cancelamento);

    public Task<CarteiraDeInvestimentos?> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Carteiras.FirstOrDefaultAsync(carteira => carteira.Id == id, cancelamento);

    public Task<CarteiraDeInvestimentos?> ObterComAlocacoesAsync(
        Guid id,
        CancellationToken cancelamento = default) =>
        contexto.Carteiras
            .Include(carteira => carteira.AlocacoesIdeais)
            .FirstOrDefaultAsync(carteira => carteira.Id == id, cancelamento);

    public Task<bool> ExisteAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Carteiras.AnyAsync(carteira => carteira.Id == id, cancelamento);

    public void Adicionar(CarteiraDeInvestimentos carteira) => contexto.Carteiras.Add(carteira);

    public void Remover(CarteiraDeInvestimentos carteira) => contexto.Carteiras.Remove(carteira);
}

public sealed class RepositorioDeAtivos(CarteiraDbContext contexto) : IRepositorioDeAtivos
{
    public async Task<IReadOnlyList<Ativo>> ListarDaCarteiraAsync(
        Guid carteiraId,
        CancellationToken cancelamento = default) =>
        await contexto.Ativos
            .Where(ativo => ativo.CarteiraId == carteiraId)
            .OrderBy(ativo => ativo.Codigo)
            .ToListAsync(cancelamento);

    public Task<Ativo?> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Ativos.FirstOrDefaultAsync(ativo => ativo.Id == id, cancelamento);

    public Task<Ativo?> ObterPorCodigoAsync(
        Guid carteiraId,
        string codigo,
        CancellationToken cancelamento = default)
    {
        var normalizado = Ativo.NormalizarCodigo(codigo);

        return contexto.Ativos.FirstOrDefaultAsync(
            ativo => ativo.CarteiraId == carteiraId && ativo.Codigo == normalizado,
            cancelamento);
    }

    public void Adicionar(Ativo ativo) => contexto.Ativos.Add(ativo);

    public void Remover(Ativo ativo) => contexto.Ativos.Remove(ativo);
}

public sealed class RepositorioDeMovimentacoes(CarteiraDbContext contexto) : IRepositorioDeMovimentacoes
{
    public async Task<PaginaDeMovimentacoes> ListarAsync(
        FiltroDeMovimentacoes filtro,
        CancellationToken cancelamento = default)
    {
        var consulta = Filtrar(contexto.Movimentacoes.Include(movimentacao => movimentacao.Ativo), filtro);

        var total = await consulta.CountAsync(cancelamento);

        var itens = await consulta
            .OrderByDescending(movimentacao => movimentacao.Data)
            .ThenByDescending(movimentacao => movimentacao.Id)
            .Skip((filtro.Pagina - 1) * filtro.TamanhoPagina)
            .Take(filtro.TamanhoPagina)
            .ToListAsync(cancelamento);

        return new PaginaDeMovimentacoes(itens, filtro.Pagina, filtro.TamanhoPagina, total);
    }

    /// <summary>
    /// Sem paginação de propósito: é o insumo do consolidado, e preço médio pelo custo médio
    /// depende da sequência inteira. Uma página do histórico daria um preço médio errado, não um
    /// preço médio aproximado.
    /// </summary>
    public async Task<IReadOnlyList<Movimentacao>> ListarDaCarteiraAsync(
        Guid carteiraId,
        CancellationToken cancelamento = default) =>
        await contexto.Movimentacoes
            .Include(movimentacao => movimentacao.Ativo)
            .Where(movimentacao => movimentacao.CarteiraId == carteiraId)
            .OrderBy(movimentacao => movimentacao.Data)
            .ToListAsync(cancelamento);

    public async Task<IReadOnlyList<Movimentacao>> ListarDoAtivoAsync(
        Guid ativoId,
        CancellationToken cancelamento = default) =>
        await contexto.Movimentacoes
            .Where(movimentacao => movimentacao.AtivoId == ativoId)
            .OrderBy(movimentacao => movimentacao.Data)
            .ToListAsync(cancelamento);

    public Task<Movimentacao?> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Movimentacoes
            .Include(movimentacao => movimentacao.Ativo)
            .FirstOrDefaultAsync(movimentacao => movimentacao.Id == id, cancelamento);

    public Task<bool> ExisteNaCarteiraAsync(Guid carteiraId, CancellationToken cancelamento = default) =>
        contexto.Movimentacoes.AnyAsync(movimentacao => movimentacao.CarteiraId == carteiraId, cancelamento);

    public Task<bool> ExisteComAtivoAsync(Guid ativoId, CancellationToken cancelamento = default) =>
        contexto.Movimentacoes.AnyAsync(movimentacao => movimentacao.AtivoId == ativoId, cancelamento);

    public void Adicionar(Movimentacao movimentacao) => contexto.Movimentacoes.Add(movimentacao);

    public void Remover(Movimentacao movimentacao) => contexto.Movimentacoes.Remove(movimentacao);

    private static IQueryable<Movimentacao> Filtrar(
        IQueryable<Movimentacao> consulta,
        FiltroDeMovimentacoes filtro)
    {
        consulta = consulta.Where(movimentacao => movimentacao.CarteiraId == filtro.CarteiraId);

        if (filtro.AtivoId is { } ativoId)
        {
            consulta = consulta.Where(movimentacao => movimentacao.AtivoId == ativoId);
        }

        if (filtro.TipoAtivo is { } tipoAtivo)
        {
            consulta = consulta.Where(movimentacao => movimentacao.Ativo.TipoAtivo == tipoAtivo);
        }

        if (filtro.Tipo is { } tipo)
        {
            consulta = consulta.Where(movimentacao => movimentacao.Tipo == tipo);
        }

        if (filtro.DataInicio is { } inicio)
        {
            consulta = consulta.Where(movimentacao => movimentacao.Data >= inicio);
        }

        if (filtro.DataFim is { } fim)
        {
            consulta = consulta.Where(movimentacao => movimentacao.Data <= fim);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var texto = filtro.Texto.Trim();

            // Casa no código do papel e na observação — é como se procura um lançamento
            // específico ("PETR4", "bonificação").
            consulta = consulta.Where(movimentacao =>
                EF.Functions.ILike(movimentacao.Ativo.Codigo, $"%{texto}%")
                || (movimentacao.Observacao != null && EF.Functions.ILike(movimentacao.Observacao, $"%{texto}%")));
        }

        return consulta;
    }
}

public sealed class RepositorioDeAlocacoesIdeais(CarteiraDbContext contexto) : IRepositorioDeAlocacoesIdeais
{
    public async Task<IReadOnlyList<AlocacaoIdeal>> ListarDaCarteiraAsync(
        Guid carteiraId,
        CancellationToken cancelamento = default) =>
        await contexto.AlocacoesIdeais
            .Where(alocacao => alocacao.CarteiraId == carteiraId)
            .OrderBy(alocacao => alocacao.TipoAtivo)
            .ToListAsync(cancelamento);

    public Task<AlocacaoIdeal?> ObterPorTipoAsync(
        Guid carteiraId,
        TipoAtivo tipoAtivo,
        CancellationToken cancelamento = default) =>
        contexto.AlocacoesIdeais.FirstOrDefaultAsync(
            alocacao => alocacao.CarteiraId == carteiraId && alocacao.TipoAtivo == tipoAtivo,
            cancelamento);

    public void Adicionar(AlocacaoIdeal alocacao) => contexto.AlocacoesIdeais.Add(alocacao);

    public void Remover(AlocacaoIdeal alocacao) => contexto.AlocacoesIdeais.Remove(alocacao);
}

public sealed class UnidadeDeTrabalhoCarteira(CarteiraDbContext contexto) : IUnidadeDeTrabalhoCarteira
{
    public Task SalvarAsync(CancellationToken cancelamento = default) =>
        contexto.SaveChangesAsync(cancelamento);
}
