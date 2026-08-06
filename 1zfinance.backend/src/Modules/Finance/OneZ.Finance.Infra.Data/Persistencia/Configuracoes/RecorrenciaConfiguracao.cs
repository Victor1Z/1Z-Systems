using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Infra.Data.Persistencia.Referencias;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Finance.Infra.Data.Persistencia.Configuracoes;

public class RecorrenciaConfiguracao : IEntityTypeConfiguration<Recorrencia>
{
    public void Configure(EntityTypeBuilder<Recorrencia> construtor)
    {
        construtor.ToTable("recorrencia", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_recorrencia_tipo_transacao",
                "tipo_transacao IN ('Receita', 'Despesa')");

            tabela.HasCheckConstraint(
                "ck_recorrencia_unidade_frequencia",
                EnumComoTexto.ExpressaoCheck<UnidadeFrequencia>(nameof(Recorrencia.UnidadeFrequencia)));

            tabela.HasCheckConstraint(
                "ck_recorrencia_tipo_encerramento",
                EnumComoTexto.ExpressaoCheck<TipoEncerramento>(nameof(Recorrencia.TipoEncerramento)));

            tabela.HasCheckConstraint(
                "ck_recorrencia_regra_dia_inexistente",
                EnumComoTexto.ExpressaoCheck<RegraDiaInexistente>(nameof(Recorrencia.RegraDiaInexistente)));

            tabela.HasCheckConstraint(
                "ck_recorrencia_regra_fim_de_semana",
                EnumComoTexto.ExpressaoCheck<RegraFimDeSemana>(nameof(Recorrencia.RegraFimDeSemana)));

            tabela.HasCheckConstraint(
                "ck_recorrencia_intervalo_frequencia",
                "intervalo_frequencia > 0");

            tabela.HasCheckConstraint("ck_recorrencia_dia_do_mes", "dia_do_mes IS NULL OR dia_do_mes BETWEEN 1 AND 31");

            // ISO-8601: 1 = segunda … 7 = domingo.
            tabela.HasCheckConstraint("ck_recorrencia_dia_da_semana", "dia_da_semana IS NULL OR dia_da_semana BETWEEN 1 AND 7");

            // Cada forma de encerramento exige exatamente os campos que lhe correspondem —
            // sem isso é possível gravar "sem término" com data de fim e o job não sabe qual vale.
            tabela.HasCheckConstraint(
                "ck_recorrencia_encerramento_coerente",
                """
                (tipo_encerramento = 'SemTermino'   AND data_fim IS NULL AND quantidade_ocorrencias IS NULL)
             OR (tipo_encerramento = 'AteData'      AND data_fim IS NOT NULL)
             OR (tipo_encerramento = 'PorQuantidade' AND quantidade_ocorrencias > 0)
             """);
        });

        construtor.HasKey(recorrencia => recorrencia.Id);

        construtor.Property(recorrencia => recorrencia.Descricao)
            .HasMaxLength(160)
            .IsRequired();

        construtor.Property(recorrencia => recorrencia.TipoTransacao).ComoTexto();
        construtor.Property(recorrencia => recorrencia.UnidadeFrequencia).ComoTexto(10);
        construtor.Property(recorrencia => recorrencia.TipoEncerramento).ComoTexto(20);
        construtor.Property(recorrencia => recorrencia.RegraDiaInexistente).ComoTexto();
        construtor.Property(recorrencia => recorrencia.RegraFimDeSemana).ComoTexto(20);
        construtor.Property(recorrencia => recorrencia.FormaPagamento).ComoTexto();

        construtor.Property(recorrencia => recorrencia.DiaDoMes).HasColumnType("smallint");
        construtor.Property(recorrencia => recorrencia.DiaDaSemana).HasColumnType("smallint");

        construtor.Property(recorrencia => recorrencia.IntervaloFrequencia).HasDefaultValue(1);
        construtor.Property(recorrencia => recorrencia.ValorVariavel).HasDefaultValue(false);
        construtor.Property(recorrencia => recorrencia.ConsiderarFeriados).HasDefaultValue(true);
        construtor.Property(recorrencia => recorrencia.OcorrenciasGeradas).HasDefaultValue(0);
        construtor.Property(recorrencia => recorrencia.Ativa).HasDefaultValue(true);

        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(recorrencia => recorrencia.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_recorrencia_usuario");

        construtor.HasOne(recorrencia => recorrencia.Conta)
            .WithMany()
            .HasForeignKey(recorrencia => recorrencia.ContaId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_recorrencia_conta");

        construtor.HasOne(recorrencia => recorrencia.Categoria)
            .WithMany()
            .HasForeignKey(recorrencia => recorrencia.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_recorrencia_categoria");

        construtor.HasMany(recorrencia => recorrencia.Excecoes)
            .WithOne(excecao => excecao.Recorrencia)
            .HasForeignKey(excecao => excecao.RecorrenciaId)
            .OnDelete(DeleteBehavior.Cascade);

        // O job de geração varre "recorrências ativas cuja próxima execução já chegou".
        construtor.HasIndex(recorrencia => new { recorrencia.Ativa, recorrencia.ProximaExecucao })
            .HasDatabaseName("ix_recorrencia_geracao_pendente");

        construtor.HasIndex(recorrencia => recorrencia.UsuarioId)
            .HasDatabaseName("ix_recorrencia_usuario");

        construtor.Ignore(recorrencia => recorrencia.Eventos);
    }
}

public class RecorrenciaExcecaoConfiguracao : IEntityTypeConfiguration<RecorrenciaExcecao>
{
    public void Configure(EntityTypeBuilder<RecorrenciaExcecao> construtor)
    {
        construtor.ToTable("recorrencia_excecao", FinanceDbContext.Schema, tabela =>
            tabela.HasCheckConstraint(
                "ck_recorrencia_excecao_tipo",
                EnumComoTexto.ExpressaoCheck<TipoExcecaoRecorrencia>(nameof(RecorrenciaExcecao.TipoExcecao))));

        construtor.HasKey(excecao => excecao.Id);

        construtor.Property(excecao => excecao.TipoExcecao).ComoTexto();

        construtor.Property(excecao => excecao.Observacao).HasColumnType("text");

        // O job procura a exceção pela data que a regra geraria. Único: uma exceção por data,
        // senão duas regras conflitantes disputariam a mesma ocorrência.
        construtor.HasIndex(excecao => new { excecao.RecorrenciaId, excecao.DataOriginal })
            .IsUnique()
            .HasDatabaseName("ux_recorrencia_excecao_data");

        construtor.Ignore(excecao => excecao.Eventos);
    }
}
