using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Enums;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Carteira.Infra.Data.Persistencia.Configuracoes;

public class AtivoConfiguracao : IEntityTypeConfiguration<Ativo>
{
    public void Configure(EntityTypeBuilder<Ativo> construtor)
    {
        construtor.ToTable("ativo", CarteiraDbContext.Schema, tabela =>
            tabela.HasCheckConstraint(
                "ck_ativo_tipo",
                EnumComoTexto.ExpressaoCheck<TipoAtivo>(nameof(Ativo.TipoAtivo))));

        construtor.HasKey(ativo => ativo.Id);

        construtor.Property(ativo => ativo.Codigo)
            .HasMaxLength(20)
            .IsRequired();

        construtor.Property(ativo => ativo.TipoAtivo).ComoTexto();

        construtor.Property(ativo => ativo.Nome)
            .HasMaxLength(160);

        construtor.HasOne(ativo => ativo.Carteira)
            .WithMany(carteira => carteira.Ativos)
            .HasForeignKey(ativo => ativo.CarteiraId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_ativo_carteira");

        // Um papel existe uma vez só por carteira: é o índice que sustenta o cadastro implícito
        // do ativo na tela de movimentação. Sem ele, duas compras de PETR4 lançadas em paralelo
        // criariam dois ativos e o preço médio sairia calculado sobre metade do histórico.
        construtor.HasIndex(ativo => new { ativo.CarteiraId, ativo.Codigo })
            .IsUnique()
            .HasDatabaseName("ux_ativo_carteira_codigo");

        construtor.Ignore(ativo => ativo.Eventos);
    }
}
