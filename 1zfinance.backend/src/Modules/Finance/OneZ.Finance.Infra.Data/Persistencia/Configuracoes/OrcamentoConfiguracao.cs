using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Infra.Data.Persistencia.Referencias;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Finance.Infra.Data.Persistencia.Configuracoes;

public class OrcamentoConfiguracao : IEntityTypeConfiguration<Orcamento>
{
    public void Configure(EntityTypeBuilder<Orcamento> construtor)
    {
        construtor.ToTable("orcamento", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_orcamento_tipo_calculo",
                EnumComoTexto.ExpressaoCheck<TipoCalculoOrcamento>(nameof(Orcamento.TipoCalculo)));

            tabela.HasCheckConstraint("ck_orcamento_valor_limite", "valor_limite > 0");

            tabela.HasCheckConstraint(
                "ck_orcamento_mes_referencia_dia_um",
                "date_part('day', mes_referencia) = 1");
        });

        construtor.HasKey(orcamento => orcamento.Id);

        construtor.Property(orcamento => orcamento.TipoCalculo).ComoTexto();

        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(orcamento => orcamento.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_orcamento_usuario");

        construtor.HasOne(orcamento => orcamento.Categoria)
            .WithMany()
            .HasForeignKey(orcamento => orcamento.CategoriaId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_orcamento_categoria");

        // Um orçamento por categoria por mês — dois limites para o mesmo par tornariam
        // ambíguo o "percentual consumido" da tela.
        construtor.HasIndex(orcamento => new { orcamento.CategoriaId, orcamento.MesReferencia })
            .IsUnique()
            .HasDatabaseName("uq_orcamento_categoria_mes");

        construtor.HasIndex(orcamento => new { orcamento.UsuarioId, orcamento.MesReferencia })
            .HasDatabaseName("ix_orcamento_usuario_mes");

        construtor.Ignore(orcamento => orcamento.Eventos);
    }
}

public class MetaFinanceiraConfiguracao : IEntityTypeConfiguration<MetaFinanceira>
{
    public void Configure(EntityTypeBuilder<MetaFinanceira> construtor)
    {
        construtor.ToTable("meta_financeira", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_meta_financeira_status",
                EnumComoTexto.ExpressaoCheck<StatusMetaFinanceira>(nameof(MetaFinanceira.Status)));

            tabela.HasCheckConstraint("ck_meta_financeira_valor_alvo", "valor_alvo > 0");
            tabela.HasCheckConstraint("ck_meta_financeira_valor_atual", "valor_atual >= 0");
        });

        construtor.HasKey(meta => meta.Id);

        construtor.Property(meta => meta.Nome)
            .HasMaxLength(120)
            .IsRequired();

        construtor.Property(meta => meta.Status).ComoTexto(20);

        construtor.Property(meta => meta.ValorAtual).HasDefaultValue(0m);

        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(meta => meta.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_meta_financeira_usuario");

        construtor.HasOne(meta => meta.Conta)
            .WithMany()
            .HasForeignKey(meta => meta.ContaId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_meta_financeira_conta");

        construtor.HasIndex(meta => new { meta.UsuarioId, meta.Status })
            .HasDatabaseName("ix_meta_financeira_usuario_status");

        construtor.Ignore(meta => meta.Eventos);
    }
}
