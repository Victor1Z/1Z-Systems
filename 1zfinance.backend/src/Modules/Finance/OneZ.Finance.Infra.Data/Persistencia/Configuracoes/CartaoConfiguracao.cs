using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Infra.Data.Persistencia.Referencias;

namespace OneZ.Finance.Infra.Data.Persistencia.Configuracoes;

public class CartaoConfiguracao : IEntityTypeConfiguration<Cartao>
{
    public void Configure(EntityTypeBuilder<Cartao> construtor)
    {
        construtor.ToTable("cartao", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint("ck_cartao_dia_fechamento", "dia_fechamento BETWEEN 1 AND 31");
            tabela.HasCheckConstraint("ck_cartao_dia_vencimento", "dia_vencimento BETWEEN 1 AND 31");
            tabela.HasCheckConstraint("ck_cartao_limite", "limite >= 0");
        });

        construtor.HasKey(cartao => cartao.Id);

        construtor.Property(cartao => cartao.Nome)
            .HasMaxLength(80)
            .IsRequired();

        construtor.Property(cartao => cartao.Bandeira)
            .HasMaxLength(30);

        construtor.Property(cartao => cartao.DiaFechamento)
            .HasColumnType("smallint");

        construtor.Property(cartao => cartao.DiaVencimento)
            .HasColumnType("smallint");

        construtor.Property(cartao => cartao.Ativo)
            .HasDefaultValue(true);

        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(cartao => cartao.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_cartao_usuario");

        // Restrict: a conta de pagamento não pode sumir e deixar o cartão órfão.
        construtor.HasOne(cartao => cartao.ContaPagamento)
            .WithMany()
            .HasForeignKey(cartao => cartao.ContaPagamentoId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_cartao_conta_pagamento");

        construtor.HasIndex(cartao => cartao.UsuarioId)
            .HasDatabaseName("ix_cartao_usuario");

        construtor.Ignore(cartao => cartao.Eventos);
    }
}
