using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Core.Domain.Entidades;

namespace OneZ.Core.Infra.Data.Persistencia.Configuracoes;

public class FeriadoConfiguracao : IEntityTypeConfiguration<Feriado>
{
    public void Configure(EntityTypeBuilder<Feriado> construtor)
    {
        construtor.ToTable("feriado", CoreDbContext.Schema);

        construtor.HasKey(feriado => feriado.Id);

        construtor.Property(feriado => feriado.Nome)
            .HasMaxLength(120)
            .IsRequired();

        construtor.Property(feriado => feriado.Abrangencia)
            .HasMaxLength(20)
            .IsRequired();

        construtor.Property(feriado => feriado.CodigoLocalidade)
            .HasMaxLength(10);

        // O motor de recorrência pergunta "esta data é dia útil?" a cada ocorrência gerada.
        // Sem índice, gerar 12 meses de várias séries vira varredura de tabela repetida.
        construtor.HasIndex(feriado => new { feriado.Data, feriado.Abrangencia })
            .HasDatabaseName("ix_feriado_data");

        construtor.HasIndex(feriado => new { feriado.Data, feriado.Abrangencia, feriado.CodigoLocalidade })
            .IsUnique()
            .HasDatabaseName("ux_feriado_data_abrangencia");

        construtor.Ignore(feriado => feriado.Eventos);
    }
}
