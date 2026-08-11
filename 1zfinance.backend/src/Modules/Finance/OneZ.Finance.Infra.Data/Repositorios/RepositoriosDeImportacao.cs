using Microsoft.EntityFrameworkCore;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Repositorios;
using OneZ.Finance.Infra.Data.Persistencia;

namespace OneZ.Finance.Infra.Data.Repositorios;

/// <inheritdoc cref="IRepositorioDeImportacoes"/>
/// <remarks>
/// Como nos demais repositórios do módulo, nenhuma consulta filtra por <c>usuario_id</c>: quem
/// faz isso é o filtro global do <see cref="FinanceDbContext"/>. A exceção está comentada em
/// <see cref="ObterIdentificadoresJaImportadosAsync"/>.
/// </remarks>
public sealed class RepositorioDeImportacoes(FinanceDbContext contexto) : IRepositorioDeImportacoes
{
    /// <summary>
    /// Quantos <c>FITID</c>s cabem numa cláusula <c>IN</c> por vez. O teto de parâmetros do
    /// protocolo do Postgres é 65.535; fatiar em 2.000 mantém o plano de consulta saudável e
    /// deixa o número de idas ao banco proporcional ao tamanho do extrato, não ao acaso.
    /// </summary>
    private const int TamanhoDoLoteDeConsulta = 2_000;

    public async Task<IReadOnlyList<ImportacaoDeExtrato>> ListarAsync(CancellationToken cancelamento = default) =>
        await contexto.ImportacoesDeExtrato
            .Include(importacao => importacao.Conta)
            .OrderByDescending(importacao => importacao.DataCriacao)
            .ToListAsync(cancelamento);

    public Task<ImportacaoDeExtrato?> ObterComItensAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.ImportacoesDeExtrato
            .Include(importacao => importacao.Conta)
            .Include(importacao => importacao.Itens.OrderBy(item => item.Ordem))
                .ThenInclude(item => item.Categoria)
            .FirstOrDefaultAsync(importacao => importacao.Id == id, cancelamento);

    public async Task<IReadOnlySet<string>> ObterIdentificadoresJaImportadosAsync(
        Guid contaId,
        IReadOnlyCollection<string> identificadores,
        CancellationToken cancelamento = default)
    {
        if (identificadores.Count == 0)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        // IgnoreQueryFilters de propósito, pelo mesmo motivo de
        // ObterCompetenciasDaRecorrenciaAsync: transação excluída logicamente continua ocupando o
        // FITID no índice único ux_transacao_identificador_externo. Ignorá-la faria a prévia
        // aprovar uma linha que o banco rejeitaria na confirmação. Com o filtro desligado, o
        // isolamento por usuário volta explícito logo abaixo.
        var usuarioAtualId = contexto.UsuarioAtualId;

        var encontrados = new HashSet<string>(StringComparer.Ordinal);

        foreach (var lote in identificadores.Distinct(StringComparer.Ordinal).Chunk(TamanhoDoLoteDeConsulta))
        {
            var doLote = await contexto.Transacoes
                .IgnoreQueryFilters()
                .Where(transacao => usuarioAtualId == null || transacao.UsuarioId == usuarioAtualId)
                .Where(transacao => transacao.ContaId == contaId)
                .Where(transacao => transacao.IdentificadorExterno != null
                    && lote.Contains(transacao.IdentificadorExterno))
                .Select(transacao => transacao.IdentificadorExterno!)
                .ToListAsync(cancelamento);

            encontrados.UnionWith(doLote);
        }

        return encontrados;
    }

    public Task<ImportacaoDeExtrato?> ObterPendentePorHashAsync(
        Guid contaId,
        string hashDoArquivo,
        CancellationToken cancelamento = default) =>
        contexto.ImportacoesDeExtrato
            .Where(importacao => importacao.ContaId == contaId)
            .Where(importacao => importacao.HashDoArquivo == hashDoArquivo)
            .Where(importacao => importacao.Status == StatusImportacao.Pendente)
            .OrderByDescending(importacao => importacao.DataCriacao)
            .FirstOrDefaultAsync(cancelamento);

    public void Adicionar(ImportacaoDeExtrato importacao) => contexto.ImportacoesDeExtrato.Add(importacao);
}

/// <inheritdoc cref="IRepositorioDeRegrasDeImportacao"/>
public sealed class RepositorioDeRegrasDeImportacao(FinanceDbContext contexto) : IRepositorioDeRegrasDeImportacao
{
    /// <summary>
    /// O filtro global desta entidade já devolve "as minhas mais as globais" — ver
    /// <c>FinanceDbContext.AplicarIsolamentoPorUsuario</c>. Aqui só resta filtrar as inativas.
    /// </summary>
    public async Task<IReadOnlyList<RegraDeImportacao>> ListarAplicaveisAsync(
        CancellationToken cancelamento = default) =>
        await contexto.RegrasDeImportacao
            .Where(regra => regra.Ativa)
            .ToListAsync(cancelamento);

    public async Task<IReadOnlyList<RegraDeImportacao>> ListarDoUsuarioAsync(
        CancellationToken cancelamento = default) =>
        await contexto.RegrasDeImportacao
            .Include(regra => regra.Categoria)
            .Where(regra => regra.UsuarioId != null)
            .OrderBy(regra => regra.Padrao)
            .ToListAsync(cancelamento);

    /// <summary>
    /// Só regra do usuário. O <c>UsuarioId != null</c> é o que impede alterar ou apagar uma regra
    /// do catálogo global informando o id dela — o filtro do contexto a torna <b>visível</b> para
    /// todos, e visível não pode significar editável.
    /// </summary>
    public Task<RegraDeImportacao?> ObterDoUsuarioAsync(Guid id, CancellationToken cancelamento = default) =>
        contexto.RegrasDeImportacao
            .Include(regra => regra.Categoria)
            .FirstOrDefaultAsync(regra => regra.Id == id && regra.UsuarioId != null, cancelamento);

    public Task<bool> ExisteDoUsuarioAsync(
        string padraoNormalizado,
        TipoCorrespondencia tipoCorrespondencia,
        Guid? ignorandoId,
        CancellationToken cancelamento = default) =>
        contexto.RegrasDeImportacao
            .Where(regra => regra.UsuarioId != null)
            .Where(regra => regra.Padrao == padraoNormalizado)
            .Where(regra => regra.TipoCorrespondencia == tipoCorrespondencia)
            .AnyAsync(regra => ignorandoId == null || regra.Id != ignorandoId, cancelamento);

    public void Adicionar(RegraDeImportacao regra) => contexto.RegrasDeImportacao.Add(regra);

    public void Remover(RegraDeImportacao regra) => contexto.RegrasDeImportacao.Remove(regra);
}
