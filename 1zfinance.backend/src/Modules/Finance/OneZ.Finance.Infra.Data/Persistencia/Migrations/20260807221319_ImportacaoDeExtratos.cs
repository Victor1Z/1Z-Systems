using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OneZ.Finance.Infra.Data.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class ImportacaoDeExtratos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "identificador_externo",
                schema: "finance",
                table: "transacao",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "importacao_id",
                schema: "finance",
                table: "transacao",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "importacao_de_extrato",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome_do_arquivo = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    hash_do_arquivo = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    formato = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    instituicao_origem = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    identificador_da_instituicao = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    conta_no_banco = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    periodo_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    periodo_fim = table.Column<DateOnly>(type: "date", nullable: false),
                    saldo_informado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    quantidade_lida = table.Column<int>(type: "integer", nullable: false),
                    quantidade_importada = table.Column<int>(type: "integer", nullable: false),
                    data_criacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    data_confirmacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_importacao_de_extrato", x => x.id);
                    table.CheckConstraint("ck_importacao_conclusao_coerente", "   (status = 'Pendente'  AND data_confirmacao IS NULL)\nOR (status <> 'Pendente' AND data_confirmacao IS NOT NULL)");
                    table.CheckConstraint("ck_importacao_formato", "\"formato\" IN ('Ofx')");
                    table.CheckConstraint("ck_importacao_periodo", "periodo_inicio <= periodo_fim");
                    table.CheckConstraint("ck_importacao_quantidade_coerente", "quantidade_importada >= 0 AND quantidade_importada <= quantidade_lida");
                    table.CheckConstraint("ck_importacao_status", "\"status\" IN ('Pendente', 'Confirmado', 'Descartado')");
                    table.ForeignKey(
                        name: "fk_importacao_conta",
                        column: x => x.conta_id,
                        principalSchema: "finance",
                        principalTable: "conta",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_importacao_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "regra_de_importacao",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                    padrao = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    tipo_correspondencia = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    classificacao = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    categoria_id = table.Column<Guid>(type: "uuid", nullable: true),
                    nome_categoria = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    prioridade = table.Column<int>(type: "integer", nullable: false),
                    ativa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    descricao = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_regra_de_importacao", x => x.id);
                    table.CheckConstraint("ck_regra_importacao_classificacao", "\"classificacao\" IN ('Despesa', 'Receita', 'TransferenciaInterna')");
                    table.CheckConstraint("ck_regra_importacao_correspondencia", "\"tipo_correspondencia\" IN ('Contem', 'Prefixo', 'Exato')");
                    table.CheckConstraint("ck_regra_importacao_escopo_da_categoria", "   (usuario_id IS NULL     AND categoria_id IS NULL)\nOR (usuario_id IS NOT NULL AND nome_categoria IS NULL)");
                    table.CheckConstraint("ck_regra_importacao_transferencia_sem_categoria", "classificacao <> 'TransferenciaInterna'\nOR (categoria_id IS NULL AND nome_categoria IS NULL)");
                    table.ForeignKey(
                        name: "fk_regra_importacao_categoria",
                        column: x => x.categoria_id,
                        principalSchema: "finance",
                        principalTable: "categoria",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_regra_importacao_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "item_de_importacao",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    importacao_id = table.Column<Guid>(type: "uuid", nullable: false),
                    identificador_externo = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ordem = table.Column<int>(type: "integer", nullable: false),
                    data_movimento = table.Column<DateOnly>(type: "date", nullable: false),
                    valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    eh_credito = table.Column<bool>(type: "boolean", nullable: false),
                    tipo_original = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    memo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    memo_normalizado = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    classificacao = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    categoria_id = table.Column<Guid>(type: "uuid", nullable: true),
                    conta_contrapartida_id = table.Column<Guid>(type: "uuid", nullable: true),
                    situacao = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    regra_aplicada_id = table.Column<Guid>(type: "uuid", nullable: true),
                    transacao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    transacao_contrapartida_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_item_de_importacao", x => x.id);
                    table.CheckConstraint("ck_item_importacao_classificacao", "\"classificacao\" IN ('Despesa', 'Receita', 'TransferenciaInterna')");
                    table.CheckConstraint("ck_item_importacao_situacao", "\"situacao\" IN ('Pronto', 'Duplicado', 'RequerContaDestino', 'Importado', 'Ignorado')");
                    table.CheckConstraint("ck_item_importacao_transferencia", "   (classificacao =  'TransferenciaInterna' AND categoria_id IS NULL)\nOR (classificacao <> 'TransferenciaInterna' AND conta_contrapartida_id IS NULL)");
                    table.CheckConstraint("ck_item_importacao_valor", "valor > 0");
                    table.ForeignKey(
                        name: "fk_item_importacao_categoria",
                        column: x => x.categoria_id,
                        principalSchema: "finance",
                        principalTable: "categoria",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_item_importacao_conta_contrapartida",
                        column: x => x.conta_contrapartida_id,
                        principalSchema: "finance",
                        principalTable: "conta",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_item_importacao_lote",
                        column: x => x.importacao_id,
                        principalSchema: "finance",
                        principalTable: "importacao_de_extrato",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_transacao_importacao",
                schema: "finance",
                table: "transacao",
                column: "importacao_id",
                filter: "importacao_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_transacao_identificador_externo",
                schema: "finance",
                table: "transacao",
                columns: new[] { "conta_id", "identificador_externo" },
                unique: true,
                filter: "identificador_externo IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_importacao_conta_hash",
                schema: "finance",
                table: "importacao_de_extrato",
                columns: new[] { "conta_id", "hash_do_arquivo" });

            migrationBuilder.CreateIndex(
                name: "ix_importacao_usuario_data",
                schema: "finance",
                table: "importacao_de_extrato",
                columns: new[] { "usuario_id", "data_criacao" });

            migrationBuilder.CreateIndex(
                name: "ix_item_de_importacao_categoria_id",
                schema: "finance",
                table: "item_de_importacao",
                column: "categoria_id");

            migrationBuilder.CreateIndex(
                name: "ix_item_de_importacao_conta_contrapartida_id",
                schema: "finance",
                table: "item_de_importacao",
                column: "conta_contrapartida_id");

            migrationBuilder.CreateIndex(
                name: "ix_item_importacao_lote_ordem",
                schema: "finance",
                table: "item_de_importacao",
                columns: new[] { "importacao_id", "ordem" });

            migrationBuilder.CreateIndex(
                name: "ux_item_importacao_fitid",
                schema: "finance",
                table: "item_de_importacao",
                columns: new[] { "importacao_id", "identificador_externo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_regra_de_importacao_categoria_id",
                schema: "finance",
                table: "regra_de_importacao",
                column: "categoria_id");

            migrationBuilder.CreateIndex(
                name: "ix_regra_importacao_aplicavel",
                schema: "finance",
                table: "regra_de_importacao",
                columns: new[] { "usuario_id", "ativa" });

            migrationBuilder.CreateIndex(
                name: "ux_regra_importacao_global",
                schema: "finance",
                table: "regra_de_importacao",
                columns: new[] { "padrao", "tipo_correspondencia" },
                unique: true,
                filter: "usuario_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_regra_importacao_usuario",
                schema: "finance",
                table: "regra_de_importacao",
                columns: new[] { "usuario_id", "padrao", "tipo_correspondencia" },
                unique: true,
                filter: "usuario_id IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "fk_transacao_importacao",
                schema: "finance",
                table: "transacao",
                column: "importacao_id",
                principalSchema: "finance",
                principalTable: "importacao_de_extrato",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_transacao_importacao",
                schema: "finance",
                table: "transacao");

            migrationBuilder.DropTable(
                name: "item_de_importacao",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "regra_de_importacao",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "importacao_de_extrato",
                schema: "finance");

            migrationBuilder.DropIndex(
                name: "ix_transacao_importacao",
                schema: "finance",
                table: "transacao");

            migrationBuilder.DropIndex(
                name: "ux_transacao_identificador_externo",
                schema: "finance",
                table: "transacao");

            migrationBuilder.DropColumn(
                name: "identificador_externo",
                schema: "finance",
                table: "transacao");

            migrationBuilder.DropColumn(
                name: "importacao_id",
                schema: "finance",
                table: "transacao");
        }
    }
}
