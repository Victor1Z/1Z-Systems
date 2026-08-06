using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Finance.Infra.Data.Persistencia.Configuracoes;

public class FaturaConfiguracao : IEntityTypeConfiguration<Fatura>
{
    public void Configure(EntityTypeBuilder<Fatura> construtor)
    {
        construtor.ToTable("fatura", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_fatura_status",
                EnumComoTexto.ExpressaoCheck<StatusFatura>(nameof(Fatura.Status)));

            // mes_referencia é sempre o dia 1 — sem isso, o mesmo mês entraria duas vezes
            // com dias diferentes e o índice único abaixo não protegeria nada.
            tabela.HasCheckConstraint(
                "ck_fatura_mes_referencia_dia_um",
                "date_part('day', mes_referencia) = 1");
        });

        construtor.HasKey(fatura => fatura.Id);

        construtor.Property(fatura => fatura.Status).ComoTexto(20);

        construtor.Property(fatura => fatura.ValorTotal)
            .HasDefaultValue(0m);

        construtor.HasOne(fatura => fatura.Cartao)
            .WithMany()
            .HasForeignKey(fatura => fatura.CartaoId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_fatura_cartao");

        // Um cartão tem no máximo uma fatura por mês de referência.
        construtor.HasIndex(fatura => new { fatura.CartaoId, fatura.MesReferencia })
            .IsUnique()
            .HasDatabaseName("ux_fatura_cartao_mes");

        construtor.Ignore(fatura => fatura.Eventos);
    }
}
