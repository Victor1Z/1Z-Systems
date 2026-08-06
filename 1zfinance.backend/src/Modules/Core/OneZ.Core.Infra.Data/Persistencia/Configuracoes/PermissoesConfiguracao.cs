using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Core.Domain.Entidades;

namespace OneZ.Core.Infra.Data.Persistencia.Configuracoes;

/// <summary>
/// Modelo de permissões: <c>permissao</c> · <c>papel</c> · <c>papel_permissao</c> · <c>usuario_papel</c>.
/// Agrupadas num arquivo só por formarem um único agregado de configuração.
/// </summary>
public class PermissaoConfiguracao : IEntityTypeConfiguration<Permissao>
{
    public void Configure(EntityTypeBuilder<Permissao> construtor)
    {
        construtor.ToTable("permissao", CoreDbContext.Schema);

        construtor.HasKey(permissao => permissao.Id);

        // Padrão <modulo>.<entidade>.<acao>, ex. finance.transacao.editar
        construtor.Property(permissao => permissao.Codigo)
            .HasMaxLength(120)
            .IsRequired();

        construtor.Property(permissao => permissao.Modulo)
            .HasMaxLength(40)
            .IsRequired();

        construtor.Property(permissao => permissao.Descricao)
            .HasMaxLength(255);

        construtor.HasIndex(permissao => permissao.Codigo)
            .IsUnique()
            .HasDatabaseName("ux_permissao_codigo");

        construtor.Ignore(permissao => permissao.Eventos);
    }
}

public class PapelConfiguracao : IEntityTypeConfiguration<Papel>
{
    public void Configure(EntityTypeBuilder<Papel> construtor)
    {
        construtor.ToTable("papel", CoreDbContext.Schema);

        construtor.HasKey(papel => papel.Id);

        construtor.Property(papel => papel.Nome)
            .HasMaxLength(80)
            .IsRequired();

        construtor.Property(papel => papel.Descricao)
            .HasMaxLength(255);

        construtor.HasIndex(papel => papel.Nome)
            .IsUnique()
            .HasDatabaseName("ux_papel_nome");

        construtor.HasMany(papel => papel.Permissoes)
            .WithOne(vinculo => vinculo.Papel)
            .HasForeignKey(vinculo => vinculo.PapelId)
            .OnDelete(DeleteBehavior.Cascade);

        construtor.Ignore(papel => papel.Eventos);
    }
}

public class PapelPermissaoConfiguracao : IEntityTypeConfiguration<PapelPermissao>
{
    public void Configure(EntityTypeBuilder<PapelPermissao> construtor)
    {
        construtor.ToTable("papel_permissao", CoreDbContext.Schema);

        // Chave composta: a linha É o vínculo, não tem identidade própria.
        construtor.HasKey(vinculo => new { vinculo.PapelId, vinculo.PermissaoId });

        construtor.HasOne(vinculo => vinculo.Permissao)
            .WithMany()
            .HasForeignKey(vinculo => vinculo.PermissaoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class UsuarioPapelConfiguracao : IEntityTypeConfiguration<UsuarioPapel>
{
    public void Configure(EntityTypeBuilder<UsuarioPapel> construtor)
    {
        construtor.ToTable("usuario_papel", CoreDbContext.Schema);

        construtor.HasKey(vinculo => vinculo.Id);

        construtor.Property(vinculo => vinculo.DataConcessao)
            .HasDefaultValueSql("now()");

        construtor.HasOne(vinculo => vinculo.Usuario)
            .WithMany()
            .HasForeignKey(vinculo => vinculo.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        construtor.HasOne(vinculo => vinculo.Papel)
            .WithMany()
            .HasForeignKey(vinculo => vinculo.PapelId)
            .OnDelete(DeleteBehavior.Restrict);

        construtor.HasIndex(vinculo => new { vinculo.UsuarioId, vinculo.PapelId })
            .IsUnique()
            .HasDatabaseName("ux_usuario_papel");

        construtor.Ignore(vinculo => vinculo.Eventos);
    }
}
