using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Infra.Data.Persistencia.Referencias;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Finance.Infra.Data.Persistencia.Configuracoes;

public class ContaConfiguracao : IEntityTypeConfiguration<Conta>
{
    public void Configure(EntityTypeBuilder<Conta> construtor)
    {
        construtor.ToTable("conta", FinanceDbContext.Schema, tabela =>
            tabela.HasCheckConstraint(
                "ck_conta_tipo",
                EnumComoTexto.ExpressaoCheck<TipoConta>(nameof(Conta.TipoConta))));

        construtor.HasKey(conta => conta.Id);

        construtor.Property(conta => conta.Nome)
            .HasMaxLength(120)
            .IsRequired();

        construtor.Property(conta => conta.TipoConta).ComoTexto();

        construtor.Property(conta => conta.Instituicao)
            .HasMaxLength(120);

        construtor.Property(conta => conta.SaldoInicial)
            .HasDefaultValue(0m);

        construtor.Property(conta => conta.ConsiderarNoPatrimonio)
            .HasDefaultValue(true);

        construtor.Property(conta => conta.Ativa)
            .HasDefaultValue(true);

        // FK real para core.usuario, sem navegação no domínio — ver ReferenciasDoNucleo.
        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(conta => conta.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_conta_usuario");

        construtor.HasIndex(conta => conta.UsuarioId)
            .HasDatabaseName("ix_conta_usuario");

        construtor.Ignore(conta => conta.Eventos);
    }
}
