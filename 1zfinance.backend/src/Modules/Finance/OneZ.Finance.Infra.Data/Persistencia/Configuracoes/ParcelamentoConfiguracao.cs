using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Infra.Data.Persistencia.Referencias;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Finance.Infra.Data.Persistencia.Configuracoes;

public class ParcelamentoConfiguracao : IEntityTypeConfiguration<Parcelamento>
{
    public void Configure(EntityTypeBuilder<Parcelamento> construtor)
    {
        construtor.ToTable("parcelamento", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_parcelamento_status",
                EnumComoTexto.ExpressaoCheck<StatusParcelamento>(nameof(Parcelamento.Status)));

            tabela.HasCheckConstraint("ck_parcelamento_quantidade_parcelas", "quantidade_parcelas > 0");
            tabela.HasCheckConstraint("ck_parcelamento_intervalo_meses", "intervalo_meses > 0");
            tabela.HasCheckConstraint("ck_parcelamento_valor_total", "valor_total > 0");

            // Mesma exclusividade da transação: parcelamento é conceito genérico (cartão,
            // boleto ou débito em conta), mas a origem é sempre uma só.
            tabela.HasCheckConstraint(
                "ck_parcelamento_conta_ou_cartao",
                "num_nonnulls(conta_id, cartao_id) = 1");
        });

        construtor.HasKey(parcelamento => parcelamento.Id);

        construtor.Property(parcelamento => parcelamento.Descricao)
            .HasMaxLength(160)
            .IsRequired();

        construtor.Property(parcelamento => parcelamento.Status).ComoTexto(20);

        construtor.Property(parcelamento => parcelamento.IntervaloMeses).HasDefaultValue(1);

        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(parcelamento => parcelamento.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_parcelamento_usuario");

        construtor.HasOne(parcelamento => parcelamento.Conta)
            .WithMany()
            .HasForeignKey(parcelamento => parcelamento.ContaId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_parcelamento_conta");

        construtor.HasOne(parcelamento => parcelamento.Cartao)
            .WithMany()
            .HasForeignKey(parcelamento => parcelamento.CartaoId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_parcelamento_cartao");

        construtor.HasMany(parcelamento => parcelamento.Parcelas)
            .WithOne(transacao => transacao.Parcelamento)
            .HasForeignKey(transacao => transacao.ParcelamentoId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_transacao_parcelamento");

        construtor.HasIndex(parcelamento => new { parcelamento.UsuarioId, parcelamento.Status })
            .HasDatabaseName("ix_parcelamento_usuario_status");

        construtor.Ignore(parcelamento => parcelamento.Eventos);
    }
}
