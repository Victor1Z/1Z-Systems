using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Enums;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Core.Infra.Data.Persistencia.Configuracoes;

public class UsuarioConfiguracao : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> construtor)
    {
        construtor.ToTable("usuario", CoreDbContext.Schema, tabela =>
            tabela.HasCheckConstraint(
                "ck_usuario_status",
                EnumComoTexto.ExpressaoCheck<StatusUsuario>(nameof(Usuario.Status))));

        construtor.HasKey(usuario => usuario.Id);

        construtor.Property(usuario => usuario.Nome)
            .HasMaxLength(160)
            .IsRequired();

        construtor.Property(usuario => usuario.Email)
            .HasMaxLength(255)
            .IsRequired();

        construtor.Property(usuario => usuario.SenhaHash)
            .HasMaxLength(255)
            .IsRequired();

        construtor.Property(usuario => usuario.FusoHorario)
            .HasMaxLength(60)
            .IsRequired();

        construtor.Property(usuario => usuario.Idioma)
            .HasMaxLength(10)
            .IsRequired();

        construtor.Property(usuario => usuario.Status).ComoTexto();

        construtor.Property(usuario => usuario.DataCriacao)
            .HasDefaultValueSql("now()");

        // O e-mail é a chave de login: duplicidade quebra a autenticação, não só a listagem.
        construtor.HasIndex(usuario => usuario.Email)
            .IsUnique()
            .HasDatabaseName("ux_usuario_email");

        construtor.HasMany(usuario => usuario.Preferencias)
            .WithOne(preferencia => preferencia.Usuario)
            .HasForeignKey(preferencia => preferencia.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        construtor.HasMany(usuario => usuario.Modulos)
            .WithOne(vinculo => vinculo.Usuario)
            .HasForeignKey(vinculo => vinculo.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        construtor.Ignore(usuario => usuario.Eventos);
        construtor.Ignore(usuario => usuario.PodeAutenticar);
    }
}
