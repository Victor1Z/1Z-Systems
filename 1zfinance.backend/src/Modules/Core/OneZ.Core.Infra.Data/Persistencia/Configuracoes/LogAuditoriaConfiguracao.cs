using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Enums;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Core.Infra.Data.Persistencia.Configuracoes;

public class LogAuditoriaConfiguracao : IEntityTypeConfiguration<LogAuditoria>
{
    public void Configure(EntityTypeBuilder<LogAuditoria> construtor)
    {
        construtor.ToTable("log_auditoria", CoreDbContext.Schema, tabela =>
            tabela.HasCheckConstraint(
                "ck_log_auditoria_operacao",
                EnumComoTexto.ExpressaoCheck<TipoOperacaoAuditoria>(nameof(LogAuditoria.Operacao))));

        construtor.HasKey(log => log.Id);

        construtor.Property(log => log.ModuloOrigem)
            .HasMaxLength(40)
            .IsRequired();

        construtor.Property(log => log.Entidade)
            .HasMaxLength(60)
            .IsRequired();

        construtor.Property(log => log.Operacao).ComoTexto();

        construtor.Property(log => log.ValorAnterior).HasColumnType("jsonb");

        construtor.Property(log => log.ValorPosterior).HasColumnType("jsonb");

        construtor.Property(log => log.EnderecoIp).HasMaxLength(60);

        construtor.Property(log => log.Dispositivo).HasMaxLength(255);

        construtor.Property(log => log.DataOperacao)
            .HasDefaultValueSql("now()");

        // Auditoria não é apagada junto com o usuário: o rastro precisa sobreviver à exclusão
        // da conta (exigência de LGPD é anonimizar, não perder o log).
        construtor.HasOne(log => log.Usuario)
            .WithMany()
            .HasForeignKey(log => log.UsuarioId)
            .OnDelete(DeleteBehavior.SetNull);

        construtor.HasIndex(log => new { log.Entidade, log.EntidadeId })
            .HasDatabaseName("ix_log_auditoria_entidade");

        construtor.HasIndex(log => new { log.UsuarioId, log.DataOperacao })
            .HasDatabaseName("ix_log_auditoria_usuario_data");

        construtor.Ignore(log => log.Eventos);
    }
}
