using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Infra.Data.Persistencia.Referencias;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Finance.Infra.Data.Persistencia.Configuracoes;

/// <summary>
/// <c>finance.importacao_de_extrato</c> — o lote. Ver a nota da entidade sobre por que ele existe
/// em vez de a prévia ser reprocessada a cada confirmação.
/// </summary>
public class ImportacaoDeExtratoConfiguracao : IEntityTypeConfiguration<ImportacaoDeExtrato>
{
    public void Configure(EntityTypeBuilder<ImportacaoDeExtrato> construtor)
    {
        construtor.ToTable("importacao_de_extrato", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_importacao_status",
                EnumComoTexto.ExpressaoCheck<StatusImportacao>(nameof(ImportacaoDeExtrato.Status)));

            tabela.HasCheckConstraint(
                "ck_importacao_formato",
                EnumComoTexto.ExpressaoCheck<FormatoDeExtrato>(nameof(ImportacaoDeExtrato.Formato)));

            tabela.HasCheckConstraint("ck_importacao_periodo", "periodo_inicio <= periodo_fim");

            // Contagem importada só faz sentido depois de confirmar, e nunca pode passar do que
            // foi lido — um número maior que o total do arquivo denunciaria dupla gravação.
            tabela.HasCheckConstraint(
                "ck_importacao_quantidade_coerente",
                "quantidade_importada >= 0 AND quantidade_importada <= quantidade_lida");

            tabela.HasCheckConstraint(
                "ck_importacao_conclusao_coerente",
                """
                (status = 'Pendente'  AND data_confirmacao IS NULL)
             OR (status <> 'Pendente' AND data_confirmacao IS NOT NULL)
             """);
        });

        construtor.HasKey(importacao => importacao.Id);

        construtor.Property(importacao => importacao.NomeDoArquivo).HasMaxLength(260).IsRequired();

        // SHA-256 em hexadecimal: 64 caracteres, sempre.
        construtor.Property(importacao => importacao.HashDoArquivo).HasMaxLength(64).IsRequired();

        construtor.Property(importacao => importacao.Status).ComoTexto(20);
        construtor.Property(importacao => importacao.Formato).ComoTexto(10);

        construtor.Property(importacao => importacao.InstituicaoOrigem).HasMaxLength(120);
        construtor.Property(importacao => importacao.IdentificadorDaInstituicao).HasMaxLength(40);
        construtor.Property(importacao => importacao.ContaNoBanco).HasMaxLength(60);

        construtor.Property(importacao => importacao.DataCriacao).HasDefaultValueSql("now()");

        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(importacao => importacao.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_importacao_usuario");

        // Restrict, como em toda origem de lançamento: apagar a conta não pode levar junto o
        // histórico de importações que sustentam as transações dela.
        construtor.HasOne(importacao => importacao.Conta)
            .WithMany()
            .HasForeignKey(importacao => importacao.ContaId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_importacao_conta");

        construtor.HasMany(importacao => importacao.Itens)
            .WithOne(item => item.Importacao)
            .HasForeignKey(item => item.ImportacaoId)
            // Cascade aqui é seguro e é a exceção que confirma a regra: item de importação não é
            // registro financeiro — a transação que ele gerou tem vida própria e não é tocada.
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_item_importacao_lote");

        construtor.HasIndex(importacao => new { importacao.UsuarioId, importacao.DataCriacao })
            .HasDatabaseName("ix_importacao_usuario_data");

        // Aviso de "este arquivo já foi enviado" na conta, sem varrer a tabela inteira.
        construtor.HasIndex(importacao => new { importacao.ContaId, importacao.HashDoArquivo })
            .HasDatabaseName("ix_importacao_conta_hash");

        construtor.Ignore(importacao => importacao.Eventos);

        // A coleção é exposta como IReadOnlyCollection sobre um campo privado — o EF precisa saber
        // escrever no campo, não na propriedade.
        construtor.Metadata
            .FindNavigation(nameof(ImportacaoDeExtrato.Itens))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// <c>finance.item_de_importacao</c> — uma linha do extrato dentro do lote.
/// </summary>
public class ItemDeImportacaoConfiguracao : IEntityTypeConfiguration<ItemDeImportacao>
{
    public void Configure(EntityTypeBuilder<ItemDeImportacao> construtor)
    {
        construtor.ToTable("item_de_importacao", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_item_importacao_situacao",
                EnumComoTexto.ExpressaoCheck<SituacaoDoItem>(nameof(ItemDeImportacao.Situacao)));

            tabela.HasCheckConstraint(
                "ck_item_importacao_classificacao",
                EnumComoTexto.ExpressaoCheck<ClassificacaoDeImportacao>(nameof(ItemDeImportacao.Classificacao)));

            // Valor sempre positivo: a direção mora em eh_credito, não no sinal. Mesmo desenho de
            // transacao.valor_previsto, e é o que dispensa conversão de sinal na gravação.
            tabela.HasCheckConstraint("ck_item_importacao_valor", "valor > 0");

            // Transferência não tem categoria (D-011); o resto do sistema já impõe isso em
            // transacao, e repetir aqui impede que o lote chegue à gravação já inválido.
            tabela.HasCheckConstraint(
                "ck_item_importacao_transferencia",
                """
                (classificacao =  'TransferenciaInterna' AND categoria_id IS NULL)
             OR (classificacao <> 'TransferenciaInterna' AND conta_contrapartida_id IS NULL)
             """);
        });

        construtor.HasKey(item => item.Id);

        construtor.Property(item => item.IdentificadorExterno).HasMaxLength(255).IsRequired();

        // MEMO de banco brasileiro chega perto de 200 caracteres com nome e CPF da contraparte;
        // o texto normalizado tem no máximo o mesmo tamanho.
        construtor.Property(item => item.Memo).HasMaxLength(500).IsRequired();
        construtor.Property(item => item.MemoNormalizado).HasMaxLength(500).IsRequired();
        construtor.Property(item => item.TipoOriginal).HasMaxLength(30);

        construtor.Property(item => item.Situacao).ComoTexto(25);
        construtor.Property(item => item.Classificacao).ComoTexto(25);

        construtor.HasOne(item => item.Categoria)
            .WithMany()
            .HasForeignKey(item => item.CategoriaId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_item_importacao_categoria");

        construtor.HasOne(item => item.ContaContrapartida)
            .WithMany()
            .HasForeignKey(item => item.ContaContrapartidaId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_item_importacao_conta_contrapartida");

        // Sem FK para transacao/regra de propósito: são ponteiros de rastreabilidade, e uma FK
        // com Restrict aqui impediria de excluir uma transação importada — que é operação
        // legítima e já tem exclusão lógica própria.
        construtor.HasIndex(item => new { item.ImportacaoId, item.Ordem })
            .HasDatabaseName("ix_item_importacao_lote_ordem");

        // O mesmo FITID não pode entrar duas vezes no mesmo lote: o arquivo já é desduplicado na
        // leitura, e este índice é a garantia estrutural disso.
        construtor.HasIndex(item => new { item.ImportacaoId, item.IdentificadorExterno })
            .IsUnique()
            .HasDatabaseName("ux_item_importacao_fitid");

        construtor.Ignore(item => item.Eventos);
        construtor.Ignore(item => item.TipoTransacao);
        construtor.Ignore(item => item.EhTransferencia);
        construtor.Ignore(item => item.PodeSerImportado);
    }
}

/// <summary>
/// <c>finance.regra_de_importacao</c> — o de-para <c>MEMO</c> → categoria, com os dois escopos
/// (global e do usuário) na mesma tabela. Ver a nota da entidade.
/// </summary>
public class RegraDeImportacaoConfiguracao : IEntityTypeConfiguration<RegraDeImportacao>
{
    public void Configure(EntityTypeBuilder<RegraDeImportacao> construtor)
    {
        construtor.ToTable("regra_de_importacao", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_regra_importacao_classificacao",
                EnumComoTexto.ExpressaoCheck<ClassificacaoDeImportacao>(nameof(RegraDeImportacao.Classificacao)));

            tabela.HasCheckConstraint(
                "ck_regra_importacao_correspondencia",
                EnumComoTexto.ExpressaoCheck<TipoCorrespondencia>(nameof(RegraDeImportacao.TipoCorrespondencia)));

            // Regra global não pode apontar para a linha de categoria de ninguém: cada usuário tem
            // a própria árvore, e o id de um não significa nada para o outro. Ela resolve por nome.
            tabela.HasCheckConstraint(
                "ck_regra_importacao_escopo_da_categoria",
                """
                (usuario_id IS NULL     AND categoria_id IS NULL)
             OR (usuario_id IS NOT NULL AND nome_categoria IS NULL)
             """);

            tabela.HasCheckConstraint(
                "ck_regra_importacao_transferencia_sem_categoria",
                """
                classificacao <> 'TransferenciaInterna'
                OR (categoria_id IS NULL AND nome_categoria IS NULL)
                """);
        });

        construtor.HasKey(regra => regra.Id);

        construtor.Property(regra => regra.Padrao).HasMaxLength(120).IsRequired();
        construtor.Property(regra => regra.NomeCategoria).HasMaxLength(80);
        construtor.Property(regra => regra.Descricao).HasMaxLength(120);

        construtor.Property(regra => regra.Classificacao).ComoTexto(25);
        construtor.Property(regra => regra.TipoCorrespondencia).ComoTexto(10);

        construtor.Property(regra => regra.Ativa).HasDefaultValue(true);

        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(regra => regra.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_regra_importacao_usuario");

        construtor.HasOne(regra => regra.Categoria)
            .WithMany()
            .HasForeignKey(regra => regra.CategoriaId)
            // A regra perde a sugestão, não a existência: apagar a categoria não deve derrubar a
            // regra e fazer a linha do extrato voltar a ser classificada errada em silêncio.
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_regra_importacao_categoria");

        // Dois índices únicos parciais em vez de um só sobre (usuario_id, padrao, tipo): no
        // Postgres, NULL é distinto de NULL num índice único, então o par global escaparia da
        // restrição e o catálogo de fábrica poderia ser semeado em duplicata.
        construtor.HasIndex(regra => new { regra.Padrao, regra.TipoCorrespondencia })
            .IsUnique()
            .HasFilter("usuario_id IS NULL")
            .HasDatabaseName("ux_regra_importacao_global");

        construtor.HasIndex(regra => new { regra.UsuarioId, regra.Padrao, regra.TipoCorrespondencia })
            .IsUnique()
            .HasFilter("usuario_id IS NOT NULL")
            .HasDatabaseName("ux_regra_importacao_usuario");

        // Varredura do classificador: as globais mais as de um usuário, só as ativas.
        construtor.HasIndex(regra => new { regra.UsuarioId, regra.Ativa })
            .HasDatabaseName("ix_regra_importacao_aplicavel");

        construtor.Ignore(regra => regra.Eventos);
        construtor.Ignore(regra => regra.ChaveDePrecedencia);
    }
}
