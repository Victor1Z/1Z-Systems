using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Core.Domain.Entidades;

namespace OneZ.Core.Infra.Data.Persistencia.Configuracoes;

public class SessaoConfiguracao : IEntityTypeConfiguration<Sessao>
{
    public void Configure(EntityTypeBuilder<Sessao> construtor)
    {
        construtor.ToTable("sessao", CoreDbContext.Schema);

        construtor.HasKey(sessao => sessao.Id);

        construtor.Property(sessao => sessao.RefreshTokenHash)
            .HasMaxLength(255)
            .IsRequired();

        construtor.Property(sessao => sessao.EnderecoIp).HasMaxLength(60);

        construtor.Property(sessao => sessao.Dispositivo).HasMaxLength(255);

        construtor.Property(sessao => sessao.DataCriacao)
            .HasDefaultValueSql("now()");

        construtor.HasOne(sessao => sessao.Usuario)
            .WithMany()
            .HasForeignKey(sessao => sessao.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        // O refresh recebe o token, calcula o hash e busca por ele — precisa ser único e indexado.
        construtor.HasIndex(sessao => sessao.RefreshTokenHash)
            .IsUnique()
            .HasDatabaseName("ux_sessao_refresh_token");

        // "Encerrar todas as sessões" e a limpeza de expiradas varrem por usuário.
        construtor.HasIndex(sessao => new { sessao.UsuarioId, sessao.DataExpiracao })
            .HasDatabaseName("ix_sessao_usuario_expiracao");

        construtor.Ignore(sessao => sessao.Eventos);
        construtor.Ignore(sessao => sessao.Ativa);
    }
}
