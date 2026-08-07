using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Core.Domain.Entidades;

namespace OneZ.Core.Infra.Data.Persistencia.Configuracoes;

public class UsuarioConfiguracao : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> construtor)
    {
        construtor.ToTable("usuario", CoreDbContext.Schema);

        construtor.HasKey(usuario => usuario.Id);

        // O valor vem do `sub` do Keycloak, sempre. Sem isto o EF trataria a chave como gerada
        // no banco e poderia sobrescrever o identificador que veio do token.
        construtor.Property(usuario => usuario.Id)
            .ValueGeneratedNever()
            .HasComment("Claim `sub` do Keycloak. É o identificador do usuário na plataforma inteira.");

        construtor.Property(usuario => usuario.DataCriacao)
            .HasDefaultValueSql("now()");

        construtor.HasMany(usuario => usuario.Preferencias)
            .WithOne(preferencia => preferencia.Usuario)
            .HasForeignKey(preferencia => preferencia.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        construtor.HasMany(usuario => usuario.Modulos)
            .WithOne(vinculo => vinculo.Usuario)
            .HasForeignKey(vinculo => vinculo.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        construtor.Ignore(usuario => usuario.Eventos);
    }
}
