using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Core.Domain.Entidades;

namespace OneZ.Core.Infra.Data.Persistencia.Configuracoes;

public class ArquivoConfiguracao : IEntityTypeConfiguration<Arquivo>
{
    public void Configure(EntityTypeBuilder<Arquivo> construtor)
    {
        construtor.ToTable("arquivo", CoreDbContext.Schema);

        construtor.HasKey(arquivo => arquivo.Id);

        construtor.Property(arquivo => arquivo.ModuloOrigem)
            .HasMaxLength(40)
            .IsRequired();

        construtor.Property(arquivo => arquivo.EntidadeOrigem)
            .HasMaxLength(60);

        construtor.Property(arquivo => arquivo.NomeOriginal)
            .HasMaxLength(255)
            .IsRequired();

        construtor.Property(arquivo => arquivo.TipoConteudo)
            .HasMaxLength(120)
            .IsRequired();

        construtor.Property(arquivo => arquivo.LocalArmazenamento)
            .HasMaxLength(500)
            .IsRequired();

        construtor.Property(arquivo => arquivo.DataCriacao)
            .HasDefaultValueSql("now()");

        construtor.HasOne(arquivo => arquivo.Usuario)
            .WithMany()
            .HasForeignKey(arquivo => arquivo.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        // Vínculo fraco por (entidade, id): permite achar os anexos de um registro qualquer
        // sem o núcleo conhecer as tabelas dos módulos.
        construtor.HasIndex(arquivo => new { arquivo.EntidadeOrigem, arquivo.EntidadeId })
            .HasDatabaseName("ix_arquivo_entidade_origem");

        construtor.Ignore(arquivo => arquivo.Eventos);
    }
}
