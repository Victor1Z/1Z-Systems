using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Core.Domain.Entidades;

namespace OneZ.Core.Infra.Data.Persistencia.Configuracoes;

public class NotificacaoConfiguracao : IEntityTypeConfiguration<Notificacao>
{
    public void Configure(EntityTypeBuilder<Notificacao> construtor)
    {
        construtor.ToTable("notificacao", CoreDbContext.Schema);

        construtor.HasKey(notificacao => notificacao.Id);

        construtor.Property(notificacao => notificacao.ModuloOrigem)
            .HasMaxLength(40)
            .IsRequired();

        construtor.Property(notificacao => notificacao.Tipo)
            .HasMaxLength(60)
            .IsRequired();

        construtor.Property(notificacao => notificacao.Titulo)
            .HasMaxLength(160)
            .IsRequired();

        construtor.Property(notificacao => notificacao.Mensagem)
            .HasColumnType("text")
            .IsRequired();

        construtor.Property(notificacao => notificacao.Link)
            .HasMaxLength(400);

        construtor.Property(notificacao => notificacao.DataCriacao)
            .HasDefaultValueSql("now()");

        construtor.HasOne(notificacao => notificacao.Usuario)
            .WithMany()
            .HasForeignKey(notificacao => notificacao.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        // O sino do topo lista sempre "não lidas do usuário, mais recentes primeiro".
        construtor.HasIndex(notificacao => new { notificacao.UsuarioId, notificacao.Lida, notificacao.DataCriacao })
            .HasDatabaseName("ix_notificacao_usuario_nao_lida");

        construtor.Ignore(notificacao => notificacao.Eventos);
    }
}
