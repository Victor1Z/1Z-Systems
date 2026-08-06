using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OneZ.Finance.Infra.Data.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class EsquemaInicialFinance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "finance");

            migrationBuilder.CreateTable(
                name: "categoria",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    categoria_pai_id = table.Column<Guid>(type: "uuid", nullable: true),
                    nome = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    tipo_categoria = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    icone = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    ativa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categoria", x => x.id);
                    table.CheckConstraint("ck_categoria_cor_hex", "cor IS NULL OR cor ~ '^#[0-9A-Fa-f]{6}$'");
                    table.CheckConstraint("ck_categoria_tipo", "\"tipo_categoria\" IN ('Receita', 'Despesa')");
                    table.ForeignKey(
                        name: "fk_categoria_categoria_pai",
                        column: x => x.categoria_pai_id,
                        principalSchema: "finance",
                        principalTable: "categoria",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_categoria_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "conta",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    tipo_conta = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    instituicao = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    saldo_inicial = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    data_saldo_inicial = table.Column<DateOnly>(type: "date", nullable: false),
                    considerar_no_patrimonio = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ativa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_conta", x => x.id);
                    table.CheckConstraint("ck_conta_tipo", "\"tipo_conta\" IN ('ContaCorrente', 'Poupanca', 'DinheiroFisico', 'CarteiraDigital', 'Investimentos', 'ContaConjunta', 'Outros')");
                    table.ForeignKey(
                        name: "fk_conta_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "orcamento",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    categoria_id = table.Column<Guid>(type: "uuid", nullable: false),
                    mes_referencia = table.Column<DateOnly>(type: "date", nullable: false),
                    valor_limite = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    tipo_calculo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_orcamento", x => x.id);
                    table.CheckConstraint("ck_orcamento_mes_referencia_dia_um", "date_part('day', mes_referencia) = 1");
                    table.CheckConstraint("ck_orcamento_tipo_calculo", "\"tipo_calculo\" IN ('Realizado', 'Comprometido')");
                    table.CheckConstraint("ck_orcamento_valor_limite", "valor_limite > 0");
                    table.ForeignKey(
                        name: "fk_orcamento_categoria",
                        column: x => x.categoria_id,
                        principalSchema: "finance",
                        principalTable: "categoria",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_orcamento_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cartao",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    bandeira = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    limite = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    dia_fechamento = table.Column<short>(type: "smallint", nullable: false),
                    dia_vencimento = table.Column<short>(type: "smallint", nullable: false),
                    conta_pagamento_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cartao", x => x.id);
                    table.CheckConstraint("ck_cartao_dia_fechamento", "dia_fechamento BETWEEN 1 AND 31");
                    table.CheckConstraint("ck_cartao_dia_vencimento", "dia_vencimento BETWEEN 1 AND 31");
                    table.CheckConstraint("ck_cartao_limite", "limite >= 0");
                    table.ForeignKey(
                        name: "fk_cartao_conta_pagamento",
                        column: x => x.conta_pagamento_id,
                        principalSchema: "finance",
                        principalTable: "conta",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cartao_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "meta_financeira",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    valor_alvo = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    valor_atual = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    data_alvo = table.Column<DateOnly>(type: "date", nullable: true),
                    conta_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_meta_financeira", x => x.id);
                    table.CheckConstraint("ck_meta_financeira_status", "\"status\" IN ('EmAndamento', 'Concluida', 'Cancelada')");
                    table.CheckConstraint("ck_meta_financeira_valor_alvo", "valor_alvo > 0");
                    table.CheckConstraint("ck_meta_financeira_valor_atual", "valor_atual >= 0");
                    table.ForeignKey(
                        name: "fk_meta_financeira_conta",
                        column: x => x.conta_id,
                        principalSchema: "finance",
                        principalTable: "conta",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_meta_financeira_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recorrencia",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    categoria_id = table.Column<Guid>(type: "uuid", nullable: true),
                    forma_pagamento = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    tipo_transacao = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    descricao = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    valor_padrao = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    valor_variavel = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    unidade_frequencia = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    intervalo_frequencia = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    data_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    tipo_encerramento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    data_fim = table.Column<DateOnly>(type: "date", nullable: true),
                    quantidade_ocorrencias = table.Column<int>(type: "integer", nullable: true),
                    dia_do_mes = table.Column<short>(type: "smallint", nullable: true),
                    dia_da_semana = table.Column<short>(type: "smallint", nullable: true),
                    regra_dia_inexistente = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    regra_fim_de_semana = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    considerar_feriados = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    proxima_execucao = table.Column<DateOnly>(type: "date", nullable: true),
                    ocorrencias_geradas = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    ativa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recorrencia", x => x.id);
                    table.CheckConstraint("ck_recorrencia_dia_da_semana", "dia_da_semana IS NULL OR dia_da_semana BETWEEN 1 AND 7");
                    table.CheckConstraint("ck_recorrencia_dia_do_mes", "dia_do_mes IS NULL OR dia_do_mes BETWEEN 1 AND 31");
                    table.CheckConstraint("ck_recorrencia_encerramento_coerente", "   (tipo_encerramento = 'SemTermino'   AND data_fim IS NULL AND quantidade_ocorrencias IS NULL)\nOR (tipo_encerramento = 'AteData'      AND data_fim IS NOT NULL)\nOR (tipo_encerramento = 'PorQuantidade' AND quantidade_ocorrencias > 0)");
                    table.CheckConstraint("ck_recorrencia_intervalo_frequencia", "intervalo_frequencia > 0");
                    table.CheckConstraint("ck_recorrencia_regra_dia_inexistente", "\"regra_dia_inexistente\" IN ('UltimoDiaDoMes', 'PrimeiroDiaSeguinte', 'Ignorar', 'Manual')");
                    table.CheckConstraint("ck_recorrencia_regra_fim_de_semana", "\"regra_fim_de_semana\" IN ('Manter', 'Antecipar', 'Adiar')");
                    table.CheckConstraint("ck_recorrencia_tipo_encerramento", "\"tipo_encerramento\" IN ('SemTermino', 'AteData', 'PorQuantidade')");
                    table.CheckConstraint("ck_recorrencia_tipo_transacao", "tipo_transacao IN ('Receita', 'Despesa')");
                    table.CheckConstraint("ck_recorrencia_unidade_frequencia", "\"unidade_frequencia\" IN ('Dia', 'Semana', 'Mes', 'Ano')");
                    table.ForeignKey(
                        name: "fk_recorrencia_categoria",
                        column: x => x.categoria_id,
                        principalSchema: "finance",
                        principalTable: "categoria",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recorrencia_conta",
                        column: x => x.conta_id,
                        principalSchema: "finance",
                        principalTable: "conta",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recorrencia_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "fatura",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cartao_id = table.Column<Guid>(type: "uuid", nullable: false),
                    mes_referencia = table.Column<DateOnly>(type: "date", nullable: false),
                    data_fechamento = table.Column<DateOnly>(type: "date", nullable: false),
                    data_vencimento = table.Column<DateOnly>(type: "date", nullable: false),
                    valor_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    data_pagamento = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fatura", x => x.id);
                    table.CheckConstraint("ck_fatura_mes_referencia_dia_um", "date_part('day', mes_referencia) = 1");
                    table.CheckConstraint("ck_fatura_status", "\"status\" IN ('Aberta', 'Fechada', 'Paga', 'Atrasada')");
                    table.ForeignKey(
                        name: "fk_fatura_cartao",
                        column: x => x.cartao_id,
                        principalSchema: "finance",
                        principalTable: "cartao",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "parcelamento",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    descricao = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    valor_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    quantidade_parcelas = table.Column<int>(type: "integer", nullable: false),
                    data_primeira_parcela = table.Column<DateOnly>(type: "date", nullable: false),
                    intervalo_meses = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    conta_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cartao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_parcelamento", x => x.id);
                    table.CheckConstraint("ck_parcelamento_conta_ou_cartao", "num_nonnulls(conta_id, cartao_id) = 1");
                    table.CheckConstraint("ck_parcelamento_intervalo_meses", "intervalo_meses > 0");
                    table.CheckConstraint("ck_parcelamento_quantidade_parcelas", "quantidade_parcelas > 0");
                    table.CheckConstraint("ck_parcelamento_status", "\"status\" IN ('EmAndamento', 'Concluido', 'Cancelado')");
                    table.CheckConstraint("ck_parcelamento_valor_total", "valor_total > 0");
                    table.ForeignKey(
                        name: "fk_parcelamento_cartao",
                        column: x => x.cartao_id,
                        principalSchema: "finance",
                        principalTable: "cartao",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_parcelamento_conta",
                        column: x => x.conta_id,
                        principalSchema: "finance",
                        principalTable: "conta",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_parcelamento_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recorrencia_excecao",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    recorrencia_id = table.Column<Guid>(type: "uuid", nullable: false),
                    data_original = table.Column<DateOnly>(type: "date", nullable: false),
                    data_alterada = table.Column<DateOnly>(type: "date", nullable: true),
                    valor_alterado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    tipo_excecao = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    observacao = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recorrencia_excecao", x => x.id);
                    table.CheckConstraint("ck_recorrencia_excecao_tipo", "\"tipo_excecao\" IN ('ValorAlterado', 'DataAlterada', 'Pulada')");
                    table.ForeignKey(
                        name: "fk_recorrencia_excecao_recorrencia_recorrencia_id",
                        column: x => x.recorrencia_id,
                        principalSchema: "finance",
                        principalTable: "recorrencia",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "transacao",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conta_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cartao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    categoria_id = table.Column<Guid>(type: "uuid", nullable: true),
                    recorrencia_id = table.Column<Guid>(type: "uuid", nullable: true),
                    parcelamento_id = table.Column<Guid>(type: "uuid", nullable: true),
                    transferencia_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tipo_transacao = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    descricao = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    valor_previsto = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    valor_efetivo = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    data_competencia = table.Column<DateOnly>(type: "date", nullable: false),
                    data_vencimento = table.Column<DateOnly>(type: "date", nullable: false),
                    data_liquidacao = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    forma_pagamento = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    essencial = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    fixo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    entra_no_orcamento = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    numero_parcela = table.Column<short>(type: "smallint", nullable: true),
                    total_parcelas = table.Column<short>(type: "smallint", nullable: true),
                    tags = table.Column<List<string>>(type: "text[]", nullable: false, defaultValueSql: "'{}'"),
                    observacao = table.Column<string>(type: "text", nullable: true),
                    excluido = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    data_exclusao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    usuario_responsavel_exclusao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    motivo_exclusao = table.Column<string>(type: "text", nullable: true),
                    data_criacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    data_atualizacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_transacao", x => x.id);
                    table.CheckConstraint("ck_transacao_conta_ou_cartao", "num_nonnulls(conta_id, cartao_id) = 1");
                    table.CheckConstraint("ck_transacao_forma_pagamento", "\"forma_pagamento\" IS NULL OR \"forma_pagamento\" IN ('Dinheiro', 'Debito', 'Credito', 'Pix', 'Boleto', 'TransferenciaBancaria', 'Outros')");
                    table.CheckConstraint("ck_transacao_liquidacao_coerente", "   status = 'Cancelada'\nOR (status IN ('Paga', 'Recebida')     AND data_liquidacao IS NOT NULL AND valor_efetivo IS NOT NULL)\nOR (status NOT IN ('Paga', 'Recebida') AND data_liquidacao IS NULL     AND valor_efetivo IS NULL)");
                    table.CheckConstraint("ck_transacao_par_de_transferencia", "   (transferencia_id IS NULL     AND tipo_transacao NOT IN ('TransferenciaSaida', 'TransferenciaEntrada'))\nOR (transferencia_id IS NOT NULL AND tipo_transacao IN     ('TransferenciaSaida', 'TransferenciaEntrada'))");
                    table.CheckConstraint("ck_transacao_parcela_coerente", "   (numero_parcela IS NULL AND total_parcelas IS NULL)\nOR (numero_parcela IS NOT NULL AND total_parcelas IS NOT NULL AND numero_parcela BETWEEN 1 AND total_parcelas)");
                    table.CheckConstraint("ck_transacao_status", "\"status\" IN ('Prevista', 'Pendente', 'Paga', 'Recebida', 'Atrasada', 'Cancelada')");
                    table.CheckConstraint("ck_transacao_tipo", "\"tipo_transacao\" IN ('Receita', 'Despesa', 'TransferenciaSaida', 'TransferenciaEntrada')");
                    table.CheckConstraint("ck_transacao_transferencia_sem_categoria", "tipo_transacao NOT IN ('TransferenciaSaida', 'TransferenciaEntrada')\nOR categoria_id IS NULL");
                    table.CheckConstraint("ck_transacao_valor_efetivo", "valor_efetivo IS NULL OR valor_efetivo > 0");
                    table.CheckConstraint("ck_transacao_valor_previsto", "valor_previsto > 0");
                    table.ForeignKey(
                        name: "fk_transacao_cartao",
                        column: x => x.cartao_id,
                        principalSchema: "finance",
                        principalTable: "cartao",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_transacao_categoria",
                        column: x => x.categoria_id,
                        principalSchema: "finance",
                        principalTable: "categoria",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_transacao_conta",
                        column: x => x.conta_id,
                        principalSchema: "finance",
                        principalTable: "conta",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_transacao_parcelamento",
                        column: x => x.parcelamento_id,
                        principalSchema: "finance",
                        principalTable: "parcelamento",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_transacao_recorrencia",
                        column: x => x.recorrencia_id,
                        principalSchema: "finance",
                        principalTable: "recorrencia",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_transacao_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_transacao_usuario_exclusao",
                        column: x => x.usuario_responsavel_exclusao_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "transacao_anexo",
                schema: "finance",
                columns: table => new
                {
                    transacao_id = table.Column<Guid>(type: "uuid", nullable: false),
                    arquivo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    data_vinculo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_transacao_anexo", x => new { x.transacao_id, x.arquivo_id });
                    table.ForeignKey(
                        name: "fk_transacao_anexo_arquivo",
                        column: x => x.arquivo_id,
                        principalSchema: "core",
                        principalTable: "arquivo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_transacao_anexo_transacao_transacao_id",
                        column: x => x.transacao_id,
                        principalSchema: "finance",
                        principalTable: "transacao",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_cartao_conta_pagamento_id",
                schema: "finance",
                table: "cartao",
                column: "conta_pagamento_id");

            migrationBuilder.CreateIndex(
                name: "ix_cartao_usuario",
                schema: "finance",
                table: "cartao",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_categoria_categoria_pai_id",
                schema: "finance",
                table: "categoria",
                column: "categoria_pai_id");

            migrationBuilder.CreateIndex(
                name: "ix_categoria_usuario_pai",
                schema: "finance",
                table: "categoria",
                columns: new[] { "usuario_id", "categoria_pai_id" });

            migrationBuilder.CreateIndex(
                name: "ix_conta_usuario",
                schema: "finance",
                table: "conta",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ux_fatura_cartao_mes",
                schema: "finance",
                table: "fatura",
                columns: new[] { "cartao_id", "mes_referencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_meta_financeira_conta_id",
                schema: "finance",
                table: "meta_financeira",
                column: "conta_id");

            migrationBuilder.CreateIndex(
                name: "ix_meta_financeira_usuario_status",
                schema: "finance",
                table: "meta_financeira",
                columns: new[] { "usuario_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_orcamento_usuario_mes",
                schema: "finance",
                table: "orcamento",
                columns: new[] { "usuario_id", "mes_referencia" });

            migrationBuilder.CreateIndex(
                name: "uq_orcamento_categoria_mes",
                schema: "finance",
                table: "orcamento",
                columns: new[] { "categoria_id", "mes_referencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_parcelamento_cartao_id",
                schema: "finance",
                table: "parcelamento",
                column: "cartao_id");

            migrationBuilder.CreateIndex(
                name: "ix_parcelamento_conta_id",
                schema: "finance",
                table: "parcelamento",
                column: "conta_id");

            migrationBuilder.CreateIndex(
                name: "ix_parcelamento_usuario_status",
                schema: "finance",
                table: "parcelamento",
                columns: new[] { "usuario_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_recorrencia_categoria_id",
                schema: "finance",
                table: "recorrencia",
                column: "categoria_id");

            migrationBuilder.CreateIndex(
                name: "ix_recorrencia_conta_id",
                schema: "finance",
                table: "recorrencia",
                column: "conta_id");

            migrationBuilder.CreateIndex(
                name: "ix_recorrencia_geracao_pendente",
                schema: "finance",
                table: "recorrencia",
                columns: new[] { "ativa", "proxima_execucao" });

            migrationBuilder.CreateIndex(
                name: "ix_recorrencia_usuario",
                schema: "finance",
                table: "recorrencia",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ux_recorrencia_excecao_data",
                schema: "finance",
                table: "recorrencia_excecao",
                columns: new[] { "recorrencia_id", "data_original" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_transacao_cartao_id",
                schema: "finance",
                table: "transacao",
                column: "cartao_id");

            migrationBuilder.CreateIndex(
                name: "ix_transacao_categoria_competencia",
                schema: "finance",
                table: "transacao",
                columns: new[] { "categoria_id", "data_competencia" });

            migrationBuilder.CreateIndex(
                name: "ix_transacao_conta_competencia",
                schema: "finance",
                table: "transacao",
                columns: new[] { "conta_id", "data_competencia" });

            migrationBuilder.CreateIndex(
                name: "ix_transacao_parcelamento",
                schema: "finance",
                table: "transacao",
                column: "parcelamento_id",
                filter: "parcelamento_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_transacao_status_vencimento",
                schema: "finance",
                table: "transacao",
                columns: new[] { "status", "data_vencimento" });

            migrationBuilder.CreateIndex(
                name: "ix_transacao_transferencia",
                schema: "finance",
                table: "transacao",
                column: "transferencia_id",
                filter: "transferencia_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_transacao_usuario",
                schema: "finance",
                table: "transacao",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_transacao_usuario_responsavel_exclusao_id",
                schema: "finance",
                table: "transacao",
                column: "usuario_responsavel_exclusao_id");

            migrationBuilder.CreateIndex(
                name: "ux_recorrencia_ocorrencia",
                schema: "finance",
                table: "transacao",
                columns: new[] { "recorrencia_id", "data_competencia" },
                unique: true,
                filter: "recorrencia_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_transacao_anexo_arquivo_id",
                schema: "finance",
                table: "transacao_anexo",
                column: "arquivo_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fatura",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "meta_financeira",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "orcamento",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "recorrencia_excecao",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "transacao_anexo",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "transacao",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "parcelamento",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "recorrencia",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "cartao",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "categoria",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "conta",
                schema: "finance");
        }
    }
}
