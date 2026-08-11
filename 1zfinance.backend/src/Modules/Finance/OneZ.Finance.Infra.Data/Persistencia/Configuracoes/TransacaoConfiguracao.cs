using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Infra.Data.Persistencia.Referencias;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Finance.Infra.Data.Persistencia.Configuracoes;

/// <summary>
/// A tabela central do sistema. Toda tela de listagem, todo relatório e o cálculo de saldo
/// batem aqui — por isso a lista de índices é maior que a das outras entidades.
/// </summary>
public class TransacaoConfiguracao : IEntityTypeConfiguration<Transacao>
{
    public void Configure(EntityTypeBuilder<Transacao> construtor)
    {
        construtor.ToTable("transacao", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_transacao_tipo",
                EnumComoTexto.ExpressaoCheck<TipoTransacao>(nameof(Transacao.TipoTransacao)));

            tabela.HasCheckConstraint(
                "ck_transacao_status",
                EnumComoTexto.ExpressaoCheck<StatusTransacao>(nameof(Transacao.Status)));

            tabela.HasCheckConstraint(
                "ck_transacao_forma_pagamento",
                EnumComoTexto.ExpressaoCheck<FormaPagamento>(nameof(Transacao.FormaPagamento), aceitaNulo: true));

            // Regra 7 de [[05 - Modelo de Dados]]: exatamente uma origem, nunca as duas,
            // nunca nenhuma. É o que impede uma compra de cartão de mexer no saldo da conta.
            tabela.HasCheckConstraint(
                "ck_transacao_conta_ou_cartao",
                "num_nonnulls(conta_id, cartao_id) = 1");

            // Transferência não é receita nem despesa (D-011) e por isso não tem categoria:
            // categorizá-la faria o valor aparecer nos relatórios de gasto.
            tabela.HasCheckConstraint(
                "ck_transacao_transferencia_sem_categoria",
                """
                tipo_transacao NOT IN ('TransferenciaSaida', 'TransferenciaEntrada')
                OR categoria_id IS NULL
                """);

            // As duas pontas da transferência sempre andam juntas (D-017): quem tem
            // transferencia_id tem de ser uma das duas pontas, e vice-versa.
            tabela.HasCheckConstraint(
                "ck_transacao_par_de_transferencia",
                """
                (transferencia_id IS NULL     AND tipo_transacao NOT IN ('TransferenciaSaida', 'TransferenciaEntrada'))
             OR (transferencia_id IS NOT NULL AND tipo_transacao IN     ('TransferenciaSaida', 'TransferenciaEntrada'))
             """);

            tabela.HasCheckConstraint("ck_transacao_valor_previsto", "valor_previsto > 0");
            tabela.HasCheckConstraint("ck_transacao_valor_efetivo", "valor_efetivo IS NULL OR valor_efetivo > 0");

            // Liquidada exige data e valor efetivo; ativa e não liquidada não pode ter nenhum
            // dos dois. Sem isso o cálculo de saldo somaria transação "paga" sem valor efetivo
            // (D-004: liquidação é sempre do total, não existe pagamento parcial).
            //
            // 'Cancelada' fica fora das duas exigências de propósito: D-019 permite cancelar uma
            // transação já liquidada, e o registro conserva a data/valor do que de fato aconteceu.
            // O saldo não a soma porque filtra por Paga/Recebida, e reabrir limpa os dois campos.
            tabela.HasCheckConstraint(
                "ck_transacao_liquidacao_coerente",
                """
                status = 'Cancelada'
             OR (status IN ('Paga', 'Recebida')     AND data_liquidacao IS NOT NULL AND valor_efetivo IS NOT NULL)
             OR (status NOT IN ('Paga', 'Recebida') AND data_liquidacao IS NULL     AND valor_efetivo IS NULL)
             """);

            // Parcela: ou tem os dois campos preenchidos e coerentes, ou nenhum. O IS NOT NULL
            // explícito é necessário — 'x BETWEEN 1 AND NULL' devolve NULL, e um CHECK que
            // resulta em NULL passa, deixando entrar parcela "3 de nada".
            tabela.HasCheckConstraint(
                "ck_transacao_parcela_coerente",
                """
                (numero_parcela IS NULL AND total_parcelas IS NULL)
             OR (numero_parcela IS NOT NULL AND total_parcelas IS NOT NULL AND numero_parcela BETWEEN 1 AND total_parcelas)
             """);
        });

        construtor.HasKey(transacao => transacao.Id);

        construtor.Property(transacao => transacao.Descricao)
            .HasMaxLength(160)
            .IsRequired();

        construtor.Property(transacao => transacao.TipoTransacao).ComoTexto();
        construtor.Property(transacao => transacao.Status).ComoTexto(20);
        construtor.Property(transacao => transacao.FormaPagamento).ComoTexto();

        construtor.Property(transacao => transacao.NumeroParcela).HasColumnType("smallint");
        construtor.Property(transacao => transacao.TotalParcelas).HasColumnType("smallint");

        // text[] nativo do Postgres: etiqueta é lista curta e sempre lida junto da transação —
        // uma tabela N:N aqui só acrescentaria join sem ganho.
        construtor.Property(transacao => transacao.Tags)
            .HasColumnType("text[]")
            .HasDefaultValueSql("'{}'");

        construtor.Property(transacao => transacao.Observacao).HasColumnType("text");
        construtor.Property(transacao => transacao.MotivoExclusao).HasColumnType("text");

        // FITID do extrato. 255 é o teto do campo na especificação OFX; o Nubank usa UUID.
        construtor.Property(transacao => transacao.IdentificadorExterno).HasMaxLength(255);

        construtor.Property(transacao => transacao.Essencial).HasDefaultValue(false);
        construtor.Property(transacao => transacao.Fixo).HasDefaultValue(false);
        construtor.Property(transacao => transacao.EntraNoOrcamento).HasDefaultValue(true);
        construtor.Property(transacao => transacao.Excluido).HasDefaultValue(false);

        construtor.Property(transacao => transacao.DataCriacao).HasDefaultValueSql("now()");
        construtor.Property(transacao => transacao.DataAtualizacao).HasDefaultValueSql("now()");

        // ── Relacionamentos ──────────────────────────────────────────────────
        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(transacao => transacao.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_transacao_usuario");

        // Quem excluiu logicamente (D-015). Restrict: o rastro da exclusão não pode ser perdido.
        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(transacao => transacao.UsuarioResponsavelExclusaoId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_transacao_usuario_exclusao");

        // Restrict em todas as origens: registro financeiro não é apagado em cascata.
        construtor.HasOne(transacao => transacao.Conta)
            .WithMany()
            .HasForeignKey(transacao => transacao.ContaId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_transacao_conta");

        construtor.HasOne(transacao => transacao.Cartao)
            .WithMany()
            .HasForeignKey(transacao => transacao.CartaoId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_transacao_cartao");

        construtor.HasOne(transacao => transacao.Categoria)
            .WithMany()
            .HasForeignKey(transacao => transacao.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_transacao_categoria");

        construtor.HasOne(transacao => transacao.Recorrencia)
            .WithMany()
            .HasForeignKey(transacao => transacao.RecorrenciaId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_transacao_recorrencia");

        // Lote que originou o lançamento. Sem navegação no domínio — a Transacao não precisa
        // conhecer a importação para nada, só ser rastreável até ela. Restrict pelo mesmo motivo
        // das demais origens: apagar o histórico de importação não pode levar lançamento junto.
        construtor.HasOne<ImportacaoDeExtrato>()
            .WithMany()
            .HasForeignKey(transacao => transacao.ImportacaoId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_transacao_importacao");

        construtor.HasMany(transacao => transacao.Anexos)
            .WithOne(anexo => anexo.Transacao)
            .HasForeignKey(anexo => anexo.TransacaoId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── Índices ──────────────────────────────────────────────────────────

        // Regra 1 de [[05 - Modelo de Dados]]: sem ocorrências duplicadas. É este índice —
        // e não o contador da recorrência — que garante a idempotência do job de geração
        // (D-003): rodar duas vezes, ou duas instâncias concorrentes, não duplica nada.
        construtor.HasIndex(transacao => new { transacao.RecorrenciaId, transacao.DataCompetencia })
            .IsUnique()
            .HasFilter("recorrencia_id IS NOT NULL")
            .HasDatabaseName("ux_recorrencia_ocorrencia");

        // Toda tela de listagem filtra por usuário primeiro.
        construtor.HasIndex(transacao => transacao.UsuarioId)
            .HasDatabaseName("ix_transacao_usuario");

        // Cálculo de saldo e extrato de conta.
        construtor.HasIndex(transacao => new { transacao.ContaId, transacao.DataCompetencia })
            .HasDatabaseName("ix_transacao_conta_competencia");

        // Filtros de tela e o job diário que move Prevista → Pendente → Atrasada (D-008/D-019).
        construtor.HasIndex(transacao => new { transacao.Status, transacao.DataVencimento })
            .HasDatabaseName("ix_transacao_status_vencimento");

        // Join das duas pontas da transferência.
        construtor.HasIndex(transacao => transacao.TransferenciaId)
            .HasFilter("transferencia_id IS NOT NULL")
            .HasDatabaseName("ix_transacao_transferencia");

        // Relatório de gastos por categoria no período.
        construtor.HasIndex(transacao => new { transacao.CategoriaId, transacao.DataCompetencia })
            .HasDatabaseName("ix_transacao_categoria_competencia");

        construtor.HasIndex(transacao => transacao.ParcelamentoId)
            .HasFilter("parcelamento_id IS NOT NULL")
            .HasDatabaseName("ix_transacao_parcelamento");

        // Deduplicação da importação de extrato (Campo 7 da análise): a chave é ContaId + FITID.
        // Único e **filtrado**, exatamente como ux_recorrencia_ocorrencia — e pelo mesmo motivo:
        // é o banco, e não a consulta prévia, que garante que reimportar o mesmo extrato não
        // duplica lançamento. Sem ele, dois envios simultâneos passariam pela verificação de
        // duplicidade ao mesmo tempo e ambos gravariam.
        //
        // Deliberadamente **não** exclui transação apagada logicamente: o FITID dela continua
        // ocupando a chave, e é o que impede uma linha excluída de propósito de voltar no próximo
        // import como se fosse novidade.
        construtor.HasIndex(transacao => new { transacao.ContaId, transacao.IdentificadorExterno })
            .IsUnique()
            .HasFilter("identificador_externo IS NOT NULL")
            .HasDatabaseName("ux_transacao_identificador_externo");

        construtor.HasIndex(transacao => transacao.ImportacaoId)
            .HasFilter("importacao_id IS NOT NULL")
            .HasDatabaseName("ix_transacao_importacao");

        construtor.Ignore(transacao => transacao.Eventos);
        construtor.Ignore(transacao => transacao.EhTransferencia);
        construtor.Ignore(transacao => transacao.EstaLiquidada);
        construtor.Ignore(transacao => transacao.Sinal);
    }
}

public class TransacaoAnexoConfiguracao : IEntityTypeConfiguration<TransacaoAnexo>
{
    public void Configure(EntityTypeBuilder<TransacaoAnexo> construtor)
    {
        construtor.ToTable("transacao_anexo", FinanceDbContext.Schema);

        construtor.HasKey(anexo => new { anexo.TransacaoId, anexo.ArquivoId });

        construtor.Property(anexo => anexo.DataVinculo).HasDefaultValueSql("now()");

        // FK real para core.arquivo, sem navegação no domínio — ver ReferenciasDoNucleo.
        construtor.HasOne<ArquivoExterno>()
            .WithMany()
            .HasForeignKey(anexo => anexo.ArquivoId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_transacao_anexo_arquivo");
    }
}
