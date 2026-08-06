using Microsoft.EntityFrameworkCore;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Repositorios;
using OneZ.Finance.Infra.Data.Persistencia;

namespace OneZ.Finance.Infra.Data.Repositorios;

/// <summary>
/// Implementações dos contratos de <c>OneZ.Finance.Domain/Repositorios</c>.
/// </summary>
/// <remarks>
/// Nenhuma destas consultas filtra por <c>usuario_id</c>: quem faz isso é o filtro global do
/// <see cref="FinanceDbContext"/>, aplicado no modelo. É a resposta ao risco R-07 — buscar por id
/// de outro usuário devolve <c>null</c> mesmo com o <c>Where</c> esquecido.
/// </remarks>
public sealed class RepositorioDeContas(FinanceDbContext contexto) : IRepositorioDeContas
{
    public async Task<IReadOnlyList<Conta>> ListarAsync(CancellationToken cancelamento = default) =>
        await contexto.Contas
            .OrderByDescending(conta => conta.Ativa)
            .ThenBy(conta => conta.Nome)
            .ToListAsync(cancelamento);

    public Task<Conta?> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Contas.FirstOrDefaultAsync(conta => conta.Id == id, cancelamento);

    public void Adicionar(Conta conta) => contexto.Contas.Add(conta);

    public void Remover(Conta conta) => contexto.Contas.Remove(conta);
}

public sealed class RepositorioDeCategorias(FinanceDbContext contexto) : IRepositorioDeCategorias
{
    public async Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken cancelamento = default) =>
        await contexto.Categorias
            .OrderBy(categoria => categoria.Nome)
            .ToListAsync(cancelamento);

    public Task<Categoria?> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Categorias.FirstOrDefaultAsync(categoria => categoria.Id == id, cancelamento);

    public Task<bool> TemFilhasAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Categorias.AnyAsync(categoria => categoria.CategoriaPaiId == id, cancelamento);

    public void Adicionar(Categoria categoria) => contexto.Categorias.Add(categoria);

    public void Remover(Categoria categoria) => contexto.Categorias.Remove(categoria);
}

public sealed class RepositorioDeTransacoes(FinanceDbContext contexto) : IRepositorioDeTransacoes
{
    public async Task<PaginaDeTransacoes> ListarAsync(
        FiltroDeTransacoes filtro,
        CancellationToken cancelamento = default)
    {
        var consulta = Filtrar(contexto.Transacoes, filtro);

        var total = await consulta.CountAsync(cancelamento);

        var pagina = Math.Max(1, filtro.Pagina);
        var tamanho = Math.Clamp(filtro.TamanhoPagina, 1, 200);

        var itens = await consulta
            // Conta e Categoria vêm carregadas porque a tabela mostra o nome das duas —
            // sem isto seria uma consulta por linha renderizada.
            .Include(transacao => transacao.Conta)
            .Include(transacao => transacao.Categoria)
            .OrderBy(transacao => transacao.DataVencimento)
            .ThenBy(transacao => transacao.Descricao)
            .Skip((pagina - 1) * tamanho)
            .Take(tamanho)
            .ToListAsync(cancelamento);

        return new PaginaDeTransacoes(itens, pagina, tamanho, total);
    }

    public Task<Transacao?> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Transacoes
            .Include(transacao => transacao.Conta)
            .Include(transacao => transacao.Categoria)
            .FirstOrDefaultAsync(transacao => transacao.Id == id, cancelamento);

    public async Task<IReadOnlySet<DateOnly>> ObterCompetenciasDaRecorrenciaAsync(
        Guid recorrenciaId,
        CancellationToken cancelamento = default)
    {
        // IgnoreQueryFilters de propósito: uma ocorrência excluída logicamente continua ocupando
        // a competência no índice único, então o gerador não pode tentar recriá-la. Com o filtro
        // global desligado, o isolamento por usuário volta explícito na linha seguinte.
        var usuarioAtualId = contexto.UsuarioAtualId;

        var datas = await contexto.Transacoes
            .IgnoreQueryFilters()
            .Where(transacao => usuarioAtualId == null || transacao.UsuarioId == usuarioAtualId)
            .Where(transacao => transacao.RecorrenciaId == recorrenciaId)
            .Select(transacao => transacao.DataCompetencia)
            .ToListAsync(cancelamento);

        return datas.ToHashSet();
    }

    public async Task<IReadOnlyList<Transacao>> ListarNaoLiquidadasDaRecorrenciaAsync(
        Guid recorrenciaId,
        DateOnly? aPartirDe,
        CancellationToken cancelamento = default)
    {
        var consulta = contexto.Transacoes
            .Where(transacao => transacao.RecorrenciaId == recorrenciaId)
            .Where(transacao =>
                transacao.Status == StatusTransacao.Prevista
                || transacao.Status == StatusTransacao.Pendente
                || transacao.Status == StatusTransacao.Atrasada);

        if (aPartirDe is not null)
        {
            consulta = consulta.Where(transacao => transacao.DataVencimento >= aPartirDe.Value);
        }

        return await consulta
            .OrderBy(transacao => transacao.DataVencimento)
            .ToListAsync(cancelamento);
    }

    public Task<bool> ExisteComContaAsync(Guid contaId, CancellationToken cancelamento = default) =>
        contexto.Transacoes.AnyAsync(transacao => transacao.ContaId == contaId, cancelamento);

    public Task<bool> ExisteComCategoriaAsync(Guid categoriaId, CancellationToken cancelamento = default) =>
        contexto.Transacoes.AnyAsync(transacao => transacao.CategoriaId == categoriaId, cancelamento);

    public void Adicionar(Transacao transacao) => contexto.Transacoes.Add(transacao);

    public void AdicionarVarias(IEnumerable<Transacao> transacoes) => contexto.Transacoes.AddRange(transacoes);

    /// <summary>
    /// Traduz o filtro da tela para SQL. O período casa em <c>data_vencimento</c>, e não em
    /// competência: a pergunta da listagem é "o que cai neste intervalo".
    /// </summary>
    private static IQueryable<Transacao> Filtrar(IQueryable<Transacao> consulta, FiltroDeTransacoes filtro)
    {
        if (filtro.DataInicio is not null)
        {
            consulta = consulta.Where(transacao => transacao.DataVencimento >= filtro.DataInicio.Value);
        }

        if (filtro.DataFim is not null)
        {
            consulta = consulta.Where(transacao => transacao.DataVencimento <= filtro.DataFim.Value);
        }

        if (filtro.TipoTransacao is not null)
        {
            consulta = consulta.Where(transacao => transacao.TipoTransacao == filtro.TipoTransacao.Value);
        }

        if (filtro.Status is not null)
        {
            consulta = consulta.Where(transacao => transacao.Status == filtro.Status.Value);
        }

        if (filtro.ContaId is not null)
        {
            consulta = consulta.Where(transacao => transacao.ContaId == filtro.ContaId.Value);
        }

        if (filtro.CategoriaId is not null)
        {
            consulta = consulta.Where(transacao => transacao.CategoriaId == filtro.CategoriaId.Value);
        }

        if (filtro.SomenteRecorrentes == true)
        {
            consulta = consulta.Where(transacao => transacao.RecorrenciaId != null);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            // ILIKE do Postgres: busca sem diferenciar maiúsculas sem precisar de lower() nos dois lados.
            consulta = consulta.Where(transacao =>
                EF.Functions.ILike(transacao.Descricao, $"%{filtro.Texto.Trim()}%"));
        }

        return consulta;
    }
}

public sealed class RepositorioDeRecorrencias(FinanceDbContext contexto) : IRepositorioDeRecorrencias
{
    public async Task<IReadOnlyList<Recorrencia>> ListarAsync(CancellationToken cancelamento = default) =>
        await contexto.Recorrencias
            .OrderByDescending(recorrencia => recorrencia.Ativa)
            .ThenBy(recorrencia => recorrencia.Descricao)
            .ToListAsync(cancelamento);

    public Task<Recorrencia?> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Recorrencias.FirstOrDefaultAsync(recorrencia => recorrencia.Id == id, cancelamento);

    public Task<Recorrencia?> ObterComExcecoesAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.Recorrencias
            .Include(recorrencia => recorrencia.Excecoes)
            .FirstOrDefaultAsync(recorrencia => recorrencia.Id == id, cancelamento);

    public void Adicionar(Recorrencia recorrencia) => contexto.Recorrencias.Add(recorrencia);

    public void Remover(Recorrencia recorrencia) => contexto.Recorrencias.Remove(recorrencia);
}

public sealed class RepositorioDeParcelamentos(FinanceDbContext contexto) : IRepositorioDeParcelamentos
{
    public async Task<IReadOnlyList<(Parcelamento Parcelamento, int ParcelasPagas)>> ListarComProgressoAsync(
        CancellationToken cancelamento = default)
    {
        var linhas = await contexto.Parcelamentos
            .OrderByDescending(parcelamento => parcelamento.Status == StatusParcelamento.EmAndamento)
            .ThenBy(parcelamento => parcelamento.Descricao)
            .Select(parcelamento => new
            {
                Parcelamento = parcelamento,
                ParcelasPagas = contexto.Transacoes.Count(transacao =>
                    transacao.ParcelamentoId == parcelamento.Id
                    && (transacao.Status == StatusTransacao.Paga || transacao.Status == StatusTransacao.Recebida)),
            })
            .ToListAsync(cancelamento);

        return [.. linhas.Select(linha => (linha.Parcelamento, linha.ParcelasPagas))];
    }
}

/// <inheritdoc cref="IUnidadeDeTrabalhoFinance"/>
public sealed class UnidadeDeTrabalhoFinance(FinanceDbContext contexto) : IUnidadeDeTrabalhoFinance
{
    public Task SalvarAsync(CancellationToken cancelamento = default) =>
        contexto.SaveChangesAsync(cancelamento);
}
