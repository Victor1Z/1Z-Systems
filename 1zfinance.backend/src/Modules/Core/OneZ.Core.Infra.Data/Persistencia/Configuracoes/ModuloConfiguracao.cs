using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Core.Domain.Entidades;

namespace OneZ.Core.Infra.Data.Persistencia.Configuracoes;

public class ModuloConfiguracao : IEntityTypeConfiguration<Modulo>
{
    public void Configure(EntityTypeBuilder<Modulo> construtor)
    {
        construtor.ToTable("modulo", CoreDbContext.Schema);

        construtor.HasKey(modulo => modulo.Id);

        construtor.Property(modulo => modulo.Codigo)
            .HasMaxLength(40)
            .IsRequired();

        construtor.Property(modulo => modulo.Nome)
            .HasMaxLength(80)
            .IsRequired();

        construtor.Property(modulo => modulo.Descricao)
            .HasMaxLength(400);

        construtor.Property(modulo => modulo.Icone)
            .HasMaxLength(60);

        construtor.Property(modulo => modulo.Versao)
            .HasMaxLength(20)
            .IsRequired();

        construtor.HasIndex(modulo => modulo.Codigo)
            .IsUnique()
            .HasDatabaseName("ux_modulo_codigo");

        construtor.Ignore(modulo => modulo.Eventos);
    }
}

public class UsuarioModuloConfiguracao : IEntityTypeConfiguration<UsuarioModulo>
{
    public void Configure(EntityTypeBuilder<UsuarioModulo> construtor)
    {
        construtor.ToTable("usuario_modulo", CoreDbContext.Schema);

        construtor.HasKey(vinculo => vinculo.Id);

        // jsonb (e não text) porque a configuração de módulo vai ser consultada por chave
        // quando os módulos começarem a guardar preferências estruturadas.
        construtor.Property(vinculo => vinculo.ConfiguracoesJson)
            .HasColumnType("jsonb");

        construtor.Property(vinculo => vinculo.DataAtivacao)
            .HasDefaultValueSql("now()");

        construtor.HasOne(vinculo => vinculo.Modulo)
            .WithMany()
            .HasForeignKey(vinculo => vinculo.ModuloId)
            .OnDelete(DeleteBehavior.Restrict);

        construtor.HasIndex(vinculo => new { vinculo.UsuarioId, vinculo.ModuloId })
            .IsUnique()
            .HasDatabaseName("ux_usuario_modulo");

        construtor.Ignore(vinculo => vinculo.Eventos);
    }
}
