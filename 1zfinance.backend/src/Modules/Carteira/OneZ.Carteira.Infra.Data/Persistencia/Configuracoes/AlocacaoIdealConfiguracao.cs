using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Enums;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Carteira.Infra.Data.Persistencia.Configuracoes;

public class AlocacaoIdealConfiguracao : IEntityTypeConfiguration<AlocacaoIdeal>
{
    public void Configure(EntityTypeBuilder<AlocacaoIdeal> construtor)
    {
        construtor.ToTable("alocacao_ideal", CarteiraDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_alocacao_ideal_tipo",
                EnumComoTexto.ExpressaoCheck<TipoAtivo>(nameof(AlocacaoIdeal.TipoAtivo)));

            // Percentual fora de 0–100 é dado corrompido, não preferência exótica: a entidade já
            // recusa, e o CHECK garante que nenhuma escrita fora do domínio consiga gravar.
            tabela.HasCheckConstraint(
                "ck_alocacao_ideal_percentual",
                "percentual_ideal >= 0 AND percentual_ideal <= 100");
        });

        construtor.HasKey(alocacao => alocacao.Id);

        construtor.Property(alocacao => alocacao.TipoAtivo).ComoTexto();

        construtor.Property(alocacao => alocacao.PercentualIdeal)
            .HasPrecision(5, 2);

        construtor.HasOne(alocacao => alocacao.Carteira)
            .WithMany(carteira => carteira.AlocacoesIdeais)
            .HasForeignKey(alocacao => alocacao.CarteiraId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_alocacao_ideal_carteira");

        // Uma meta por classe e por carteira (C-04). Duas linhas para "Ações" na mesma carteira
        // deixariam o indicador "Comprar?" sem resposta definida.
        construtor.HasIndex(alocacao => new { alocacao.CarteiraId, alocacao.TipoAtivo })
            .IsUnique()
            .HasDatabaseName("ux_alocacao_ideal_carteira_tipo");

        construtor.Ignore(alocacao => alocacao.Eventos);
    }
}
