using Microsoft.EntityFrameworkCore;
using OneZ.Core.Domain.Entidades;
using OneZ.Infra.CrossCutting.Persistencia.Convencoes;
using OneZ.SharedKernel.Autenticacao;

namespace OneZ.Core.Infra.Data.Persistencia;

/// <summary>
/// Contexto do schema <c>core</c> — identidade, módulos, notificações, arquivos, auditoria,
/// permissões e o calendário de feriados.
/// </summary>
/// <remarks>
/// Cada módulo tem o seu próprio <c>DbContext</c> e o seu próprio histórico de migrations
/// (<c>core.__historico_migracoes</c>), o que permite extrair um módulo para banco próprio no
/// futuro sem reescrever o modelo — princípio arquitetural nº 6.
/// </remarks>
public class CoreDbContext(DbContextOptions<CoreDbContext> opcoes, IUsuarioAtual usuarioAtual)
    : DbContext(opcoes)
{
    public const string Schema = "core";

    /// <summary>Exposto para o filtro global: precisa ser membro de instância para o EF traduzir.</summary>
    public Guid? UsuarioAtualId { get; } = usuarioAtual.Id;

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    public DbSet<PreferenciaUsuario> PreferenciasDeUsuario => Set<PreferenciaUsuario>();

    public DbSet<Modulo> Modulos => Set<Modulo>();

    public DbSet<UsuarioModulo> UsuariosModulos => Set<UsuarioModulo>();

    public DbSet<Notificacao> Notificacoes => Set<Notificacao>();

    public DbSet<Arquivo> Arquivos => Set<Arquivo>();

    public DbSet<LogAuditoria> LogsDeAuditoria => Set<LogAuditoria>();

    public DbSet<Sessao> Sessoes => Set<Sessao>();

    public DbSet<Permissao> Permissoes => Set<Permissao>();

    public DbSet<Papel> Papeis => Set<Papel>();

    public DbSet<PapelPermissao> PapeisPermissoes => Set<PapelPermissao>();

    public DbSet<UsuarioPapel> UsuariosPapeis => Set<UsuarioPapel>();

    public DbSet<Feriado> Feriados => Set<Feriado>();

    protected override void ConfigureConventions(ModelConfigurationBuilder construtor)
    {
        // D-014: dinheiro é decimal(18,2) em toda a plataforma. Ponto flutuante é proibido —
        // erro de arredondamento em valor monetário é bug garantido.
        construtor.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder construtor)
    {
        construtor.HasDefaultSchema(Schema);
        construtor.ApplyConfigurationsFromAssembly(typeof(CoreDbContext).Assembly);

        AplicarIsolamentoPorUsuario(construtor);

        construtor.AplicarNomenclaturaSnakeCase();

        base.OnModelCreating(construtor);
    }

    /// <summary>
    /// Filtro global de isolamento por usuário (regra 6 de [[05 - Modelo de Dados]], risco R-07).
    /// </summary>
    /// <remarks>
    /// <see cref="Usuario"/> fica <b>de fora</b> por necessidade: o login precisa buscar por e-mail
    /// antes de existir usuário autenticado. O mesmo vale para <see cref="Modulo"/>, que é catálogo
    /// global, e <see cref="Feriado"/>, que é dado de referência compartilhado.
    /// </remarks>
    private void AplicarIsolamentoPorUsuario(ModelBuilder construtor)
    {
        construtor.Entity<PreferenciaUsuario>().HasQueryFilter(
            preferencia => UsuarioAtualId == null || preferencia.UsuarioId == UsuarioAtualId);

        construtor.Entity<UsuarioModulo>().HasQueryFilter(
            vinculo => UsuarioAtualId == null || vinculo.UsuarioId == UsuarioAtualId);

        construtor.Entity<Notificacao>().HasQueryFilter(
            notificacao => UsuarioAtualId == null || notificacao.UsuarioId == UsuarioAtualId);

        construtor.Entity<Arquivo>().HasQueryFilter(
            arquivo => UsuarioAtualId == null || arquivo.UsuarioId == UsuarioAtualId);

        construtor.Entity<Sessao>().HasQueryFilter(
            sessao => UsuarioAtualId == null || sessao.UsuarioId == UsuarioAtualId);

        construtor.Entity<UsuarioPapel>().HasQueryFilter(
            vinculo => UsuarioAtualId == null || vinculo.UsuarioId == UsuarioAtualId);
    }
}
