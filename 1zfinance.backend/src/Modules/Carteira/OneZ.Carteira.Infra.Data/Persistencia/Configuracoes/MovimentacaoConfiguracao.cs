using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Enums;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Carteira.Infra.Data.Persistencia.Configuracoes;

public class MovimentacaoConfiguracao : IEntityTypeConfiguration<Movimentacao>
{
    public void Configure(EntityTypeBuilder<Movimentacao> construtor)
    {
        construtor.ToTable("movimentacao", CarteiraDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_movimentacao_tipo",
                EnumComoTexto.ExpressaoCheck<TipoMovimentacao>(nameof(Movimentacao.Tipo)));

            // Quantidade e preço positivos são invariante da entidade; o CHECK é a mesma regra no
            // banco, para o caso de escrita que não passe pelo domínio (migração de dados, script
            // de correção). Custo pode ser zero — corretora sem taxa existe —, mas não negativo.
            tabela.HasCheckConstraint(
                "ck_movimentacao_quantidade",
                "quantidade > 0");

            tabela.HasCheckConstraint(
                "ck_movimentacao_preco",
                "preco_unitario > 0");

            tabela.HasCheckConstraint(
                "ck_movimentacao_custos",
                "outros_custos >= 0");

            // Provento não tem quantidade nem custo próprios: é gravado com quantidade 1 e o
            // valor recebido no preço unitário (ver Movimentacao.RegistrarProvento). O CHECK
            // impede que uma escrita fora do domínio invente um provento de 300 cotas com
            // corretagem, que a CalculadoraDePosicao contabilizaria errado.
            tabela.HasCheckConstraint(
                "ck_movimentacao_provento_uniforme",
                "tipo <> 'Provento' OR (quantidade = 1 AND outros_custos = 0)");
        });

        construtor.HasKey(movimentacao => movimentacao.Id);

        construtor.Property(movimentacao => movimentacao.Tipo).ComoTexto();

        // Duas exceções conscientes ao DECIMAL(18,2) da convenção do módulo:
        //
        //  - quantidade (18,8) porque cripto se compra em fração, e 0,00000001 BTC arredondado a
        //    duas casas viraria zero — a posição inteira desapareceria;
        //  - preço unitário (18,6) para que quantidade × preço não derive do valor real da nota
        //    de corretagem em papel de centavo.
        //
        // Nenhum dos dois é valor monetário no sentido de D-014: o que a decisão protege é o
        // dinheiro (custo, saldo, provento), e esses continuam em duas casas.
        construtor.Property(movimentacao => movimentacao.Quantidade)
            .HasPrecision(18, 8);

        construtor.Property(movimentacao => movimentacao.PrecoUnitario)
            .HasPrecision(18, 6);

        construtor.Property(movimentacao => movimentacao.OutrosCustos)
            .HasDefaultValue(0m);

        construtor.Property(movimentacao => movimentacao.Observacao)
            .HasMaxLength(500);

        construtor.HasOne(movimentacao => movimentacao.Ativo)
            .WithMany(ativo => ativo.Movimentacoes)
            .HasForeignKey(movimentacao => movimentacao.AtivoId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_movimentacao_ativo");

        // A segunda FK é o preço de manter carteira_id na linha (ver a nota na entidade). Que ela
        // aponte para a mesma carteira do ativo é invariante de serviço, não do banco: garantir
        // isso no schema exigiria chave alternativa composta em `ativo` e uma FK de duas colunas,
        // o que dobra o índice de uma tabela que só cresce. O serviço deriva sempre a carteira a
        // partir do ativo, nunca do payload — é lá que a coerência é fechada.
        construtor.HasOne(movimentacao => movimentacao.Carteira)
            .WithMany()
            .HasForeignKey(movimentacao => movimentacao.CarteiraId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_movimentacao_carteira");

        // O consolidado lê o histórico inteiro de uma carteira ordenado por data — é a consulta
        // mais quente do módulo, roda a cada abertura do dashboard.
        construtor.HasIndex(movimentacao => new { movimentacao.CarteiraId, movimentacao.Data })
            .HasDatabaseName("ix_movimentacao_carteira_data");

        construtor.HasIndex(movimentacao => new { movimentacao.AtivoId, movimentacao.Data })
            .HasDatabaseName("ix_movimentacao_ativo_data");

        construtor.Ignore(movimentacao => movimentacao.Eventos);

        // Derivados de quantidade, preço e tipo — não são coluna, pelo mesmo motivo que
        // finance.conta não tem saldo_atual (D-018).
        construtor.Ignore(movimentacao => movimentacao.ValorBruto);
        construtor.Ignore(movimentacao => movimentacao.ValorLiquido);
    }
}
