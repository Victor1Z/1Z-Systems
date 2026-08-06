using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Core.Domain.Entidades;

namespace OneZ.Core.Infra.Data.Persistencia.Configuracoes;

public class PreferenciaUsuarioConfiguracao : IEntityTypeConfiguration<PreferenciaUsuario>
{
    public void Configure(EntityTypeBuilder<PreferenciaUsuario> construtor)
    {
        construtor.ToTable("preferencia_usuario", CoreDbContext.Schema);

        construtor.HasKey(preferencia => preferencia.Id);

        construtor.Property(preferencia => preferencia.Chave)
            .HasMaxLength(120)
            .IsRequired();

        construtor.Property(preferencia => preferencia.Valor)
            .HasColumnType("text");

        construtor.HasIndex(preferencia => new { preferencia.UsuarioId, preferencia.Chave })
            .IsUnique()
            .HasDatabaseName("ux_preferencia_usuario_chave");

        construtor.Ignore(preferencia => preferencia.Eventos);
    }
}
