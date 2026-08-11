using Microsoft.EntityFrameworkCore;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Infra.Data.Persistencia.Referencias;
using OneZ.Infra.CrossCutting.Persistencia.Convencoes;
using OneZ.SharedKernel.Autenticacao;

namespace OneZ.Finance.Infra.Data.Persistencia;

/// <summary>
/// Contexto do schema <c>finance</c> — o módulo 1Z Finance inteiro.
/// </summary>
public class FinanceDbContext(DbContextOptions<FinanceDbContext> opcoes, IUsuarioAtual usuarioAtual)
    : DbContext(opcoes)
{
    public const string Schema = "finance";

    /// <summary>Schema do núcleo, referenciado pelas FKs de <c>usuario_id</c> e <c>arquivo_id</c>.</summary>
    public const string SchemaDoNucleo = "core";

    public Guid? UsuarioAtualId { get; } = usuarioAtual.Id;

    public DbSet<Conta> Contas => Set<Conta>();

    public DbSet<Categoria> Categorias => Set<Categoria>();

    public DbSet<Cartao> Cartoes => Set<Cartao>();

    public DbSet<Fatura> Faturas => Set<Fatura>();

    public DbSet<Recorrencia> Recorrencias => Set<Recorrencia>();

    public DbSet<RecorrenciaExcecao> RecorrenciaExcecoes => Set<RecorrenciaExcecao>();

    public DbSet<Parcelamento> Parcelamentos => Set<Parcelamento>();

    public DbSet<Transacao> Transacoes => Set<Transacao>();

    public DbSet<TransacaoAnexo> TransacaoAnexos => Set<TransacaoAnexo>();

    public DbSet<Orcamento> Orcamentos => Set<Orcamento>();

    public DbSet<MetaFinanceira> MetasFinanceiras => Set<MetaFinanceira>();

    public DbSet<ImportacaoDeExtrato> ImportacoesDeExtrato => Set<ImportacaoDeExtrato>();

    public DbSet<ItemDeImportacao> ItensDeImportacao => Set<ItemDeImportacao>();

    public DbSet<RegraDeImportacao> RegrasDeImportacao => Set<RegraDeImportacao>();

    protected override void ConfigureConventions(ModelConfigurationBuilder construtor)
    {
        // D-014: DECIMAL(18,2) em todo valor monetário.
        construtor.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder construtor)
    {
        construtor.HasDefaultSchema(Schema);

        MapearReferenciasDoNucleo(construtor);

        construtor.ApplyConfigurationsFromAssembly(typeof(FinanceDbContext).Assembly);

        AplicarIsolamentoPorUsuario(construtor);

        construtor.AplicarNomenclaturaSnakeCase();

        base.OnModelCreating(construtor);
    }

    /// <summary>
    /// Registra as tabelas do núcleo referenciadas pelas FKs, sem incluí-las nas migrations
    /// deste módulo — quem cria <c>core.usuario</c> e <c>core.arquivo</c> é o CoreDbContext.
    /// </summary>
    private static void MapearReferenciasDoNucleo(ModelBuilder construtor)
    {
        construtor.Entity<UsuarioExterno>(entidade =>
        {
            entidade.ToTable("usuario", SchemaDoNucleo, tabela => tabela.ExcludeFromMigrations());
            entidade.HasKey(usuario => usuario.Id);
            entidade.Property(usuario => usuario.Id).HasColumnName("id");
        });

        construtor.Entity<ArquivoExterno>(entidade =>
        {
            entidade.ToTable("arquivo", SchemaDoNucleo, tabela => tabela.ExcludeFromMigrations());
            entidade.HasKey(arquivo => arquivo.Id);
            entidade.Property(arquivo => arquivo.Id).HasColumnName("id");
        });
    }

    /// <summary>
    /// Filtro global de isolamento por usuário — regra 6 de [[05 - Modelo de Dados]] e risco R-07
    /// (IDOR). Aplicado no modelo, não em cada query: buscar uma transação por id pertencente a
    /// outro usuário devolve "não encontrado", mesmo que o desenvolvedor esqueça o <c>Where</c>.
    /// </summary>
    /// <remarks>
    /// As lambdas capturam <see cref="UsuarioAtualId"/> de propósito: o EF Core transforma isso em
    /// parâmetro de consulta reavaliado a cada execução, não em constante congelada no modelo.
    ///
    /// Quando <see cref="UsuarioAtualId"/> é nulo (job agendado, migration, seed) o filtro não
    /// restringe — background job precisa enxergar todos os usuários.
    ///
    /// <see cref="Transacao"/> leva um segundo predicado: exclusão lógica (D-015) esconde o
    /// registro das consultas sem apagá-lo do banco.
    /// </remarks>
    private void AplicarIsolamentoPorUsuario(ModelBuilder construtor)
    {
        construtor.Entity<Conta>().HasQueryFilter(
            conta => UsuarioAtualId == null || conta.UsuarioId == UsuarioAtualId);

        construtor.Entity<Categoria>().HasQueryFilter(
            categoria => UsuarioAtualId == null || categoria.UsuarioId == UsuarioAtualId);

        construtor.Entity<Cartao>().HasQueryFilter(
            cartao => UsuarioAtualId == null || cartao.UsuarioId == UsuarioAtualId);

        construtor.Entity<Recorrencia>().HasQueryFilter(
            recorrencia => UsuarioAtualId == null || recorrencia.UsuarioId == UsuarioAtualId);

        construtor.Entity<Parcelamento>().HasQueryFilter(
            parcelamento => UsuarioAtualId == null || parcelamento.UsuarioId == UsuarioAtualId);

        construtor.Entity<Orcamento>().HasQueryFilter(
            orcamento => UsuarioAtualId == null || orcamento.UsuarioId == UsuarioAtualId);

        construtor.Entity<MetaFinanceira>().HasQueryFilter(
            meta => UsuarioAtualId == null || meta.UsuarioId == UsuarioAtualId);

        construtor.Entity<Transacao>().HasQueryFilter(
            transacao => (UsuarioAtualId == null || transacao.UsuarioId == UsuarioAtualId) && !transacao.Excluido);

        // Estas três não têm usuario_id próprio: herdam o dono pela entidade pai. O filtro
        // acompanha para o EF não avisar de inconsistência entre pai filtrado e filho livre.
        construtor.Entity<Fatura>().HasQueryFilter(
            fatura => UsuarioAtualId == null || fatura.Cartao.UsuarioId == UsuarioAtualId);

        construtor.Entity<RecorrenciaExcecao>().HasQueryFilter(
            excecao => UsuarioAtualId == null || excecao.Recorrencia.UsuarioId == UsuarioAtualId);

        construtor.Entity<TransacaoAnexo>().HasQueryFilter(
            anexo => (UsuarioAtualId == null || anexo.Transacao.UsuarioId == UsuarioAtualId) && !anexo.Transacao.Excluido);

        construtor.Entity<ImportacaoDeExtrato>().HasQueryFilter(
            importacao => UsuarioAtualId == null || importacao.UsuarioId == UsuarioAtualId);

        construtor.Entity<ItemDeImportacao>().HasQueryFilter(
            item => UsuarioAtualId == null || item.Importacao!.UsuarioId == UsuarioAtualId);

        // Único filtro do módulo que não é "só o que é meu": a tabela de regras guarda os dois
        // escopos (ver RegraDeImportacao), e o catálogo global — usuario_id nulo — é justamente o
        // que precisa ser visível para todo mundo. O isolamento continua íntegro porque regra de
        // um usuário permanece invisível para outro; o que se abre é apenas o que não é de ninguém.
        construtor.Entity<RegraDeImportacao>().HasQueryFilter(
            regra => UsuarioAtualId == null || regra.UsuarioId == null || regra.UsuarioId == UsuarioAtualId);
    }
}
