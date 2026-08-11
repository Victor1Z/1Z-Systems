using Microsoft.EntityFrameworkCore;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Infra.Data.Persistencia.Referencias;
using OneZ.Infra.CrossCutting.Persistencia.Convencoes;
using OneZ.SharedKernel.Autenticacao;

namespace OneZ.Carteira.Infra.Data.Persistencia;

/// <summary>
/// Contexto do schema <c>carteira</c> — o módulo 1Z Carteira inteiro.
/// </summary>
public class CarteiraDbContext(DbContextOptions<CarteiraDbContext> opcoes, IUsuarioAtual usuarioAtual)
    : DbContext(opcoes)
{
    public const string Schema = "carteira";

    /// <summary>Schema do núcleo, referenciado pela FK de <c>usuario_id</c>.</summary>
    public const string SchemaDoNucleo = "core";

    public Guid? UsuarioAtualId { get; } = usuarioAtual.Id;

    public DbSet<CarteiraDeInvestimentos> Carteiras => Set<CarteiraDeInvestimentos>();

    public DbSet<Ativo> Ativos => Set<Ativo>();

    public DbSet<Movimentacao> Movimentacoes => Set<Movimentacao>();

    public DbSet<AlocacaoIdeal> AlocacoesIdeais => Set<AlocacaoIdeal>();

    protected override void ConfigureConventions(ModelConfigurationBuilder construtor)
    {
        // D-014: DECIMAL(18,2) em todo valor monetário, como no Finance. Quantidade e preço
        // unitário escapam desta convenção na configuração de Movimentacao — dois casos, ambos
        // documentados lá.
        construtor.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder construtor)
    {
        construtor.HasDefaultSchema(Schema);

        MapearReferenciasDoNucleo(construtor);

        construtor.ApplyConfigurationsFromAssembly(typeof(CarteiraDbContext).Assembly);

        AplicarIsolamentoPorUsuario(construtor);

        construtor.AplicarNomenclaturaSnakeCase();

        base.OnModelCreating(construtor);
    }

    /// <inheritdoc cref="UsuarioExterno"/>
    private static void MapearReferenciasDoNucleo(ModelBuilder construtor) =>
        construtor.Entity<UsuarioExterno>(entidade =>
        {
            entidade.ToTable("usuario", SchemaDoNucleo, tabela => tabela.ExcludeFromMigrations());
            entidade.HasKey(usuario => usuario.Id);
            entidade.Property(usuario => usuario.Id).HasColumnName("id");
        });

    /// <summary>
    /// Filtro global de isolamento — mesma regra e mesmo motivo do <c>FinanceDbContext</c>
    /// (risco R-07, IDOR), com um nível a mais de profundidade.
    /// </summary>
    /// <remarks>
    /// Só <see cref="CarteiraDeInvestimentos"/> tem <c>usuario_id</c> próprio. Ativo, movimentação
    /// e alocação ideal pertencem a uma carteira, e é dela que herdam o dono — o filtro acompanha
    /// essa cadeia em vez de duplicar <c>usuario_id</c> em quatro tabelas, o que criaria a
    /// possibilidade de um ativo com dono diferente do da própria carteira.
    ///
    /// Nulo continua significando "sem restrição", para migration e seed, exatamente como no
    /// Finance.
    /// </remarks>
    private void AplicarIsolamentoPorUsuario(ModelBuilder construtor)
    {
        construtor.Entity<CarteiraDeInvestimentos>().HasQueryFilter(
            carteira => UsuarioAtualId == null || carteira.UsuarioId == UsuarioAtualId);

        construtor.Entity<Ativo>().HasQueryFilter(
            ativo => UsuarioAtualId == null || ativo.Carteira.UsuarioId == UsuarioAtualId);

        construtor.Entity<Movimentacao>().HasQueryFilter(
            movimentacao => UsuarioAtualId == null || movimentacao.Carteira.UsuarioId == UsuarioAtualId);

        construtor.Entity<AlocacaoIdeal>().HasQueryFilter(
            alocacao => UsuarioAtualId == null || alocacao.Carteira.UsuarioId == UsuarioAtualId);
    }
}
