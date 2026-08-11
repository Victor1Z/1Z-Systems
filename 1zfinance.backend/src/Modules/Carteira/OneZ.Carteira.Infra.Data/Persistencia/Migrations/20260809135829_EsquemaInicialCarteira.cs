using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OneZ.Carteira.Infra.Data.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class EsquemaInicialCarteira : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "carteira");

            migrationBuilder.CreateTable(
                name: "carteira",
                schema: "carteira",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    descricao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ativa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_carteira", x => x.id);
                    table.ForeignKey(
                        name: "fk_carteira_usuario",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "alocacao_ideal",
                schema: "carteira",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    carteira_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_ativo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    percentual_ideal = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_alocacao_ideal", x => x.id);
                    table.CheckConstraint("ck_alocacao_ideal_percentual", "percentual_ideal >= 0 AND percentual_ideal <= 100");
                    table.CheckConstraint("ck_alocacao_ideal_tipo", "\"tipo_ativo\" IN ('Acao', 'Fii', 'Etf', 'Cripto', 'RendaFixa', 'Outro')");
                    table.ForeignKey(
                        name: "fk_alocacao_ideal_carteira",
                        column: x => x.carteira_id,
                        principalSchema: "carteira",
                        principalTable: "carteira",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ativo",
                schema: "carteira",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    carteira_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    tipo_ativo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    nome = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ativo", x => x.id);
                    table.CheckConstraint("ck_ativo_tipo", "\"tipo_ativo\" IN ('Acao', 'Fii', 'Etf', 'Cripto', 'RendaFixa', 'Outro')");
                    table.ForeignKey(
                        name: "fk_ativo_carteira",
                        column: x => x.carteira_id,
                        principalSchema: "carteira",
                        principalTable: "carteira",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "movimentacao",
                schema: "carteira",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    carteira_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ativo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    data = table.Column<DateOnly>(type: "date", nullable: false),
                    quantidade = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    preco_unitario = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    outros_custos = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    observacao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_movimentacao", x => x.id);
                    table.CheckConstraint("ck_movimentacao_custos", "outros_custos >= 0");
                    table.CheckConstraint("ck_movimentacao_preco", "preco_unitario > 0");
                    table.CheckConstraint("ck_movimentacao_provento_uniforme", "tipo <> 'Provento' OR (quantidade = 1 AND outros_custos = 0)");
                    table.CheckConstraint("ck_movimentacao_quantidade", "quantidade > 0");
                    table.CheckConstraint("ck_movimentacao_tipo", "\"tipo\" IN ('Compra', 'Venda', 'Provento')");
                    table.ForeignKey(
                        name: "fk_movimentacao_ativo",
                        column: x => x.ativo_id,
                        principalSchema: "carteira",
                        principalTable: "ativo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_movimentacao_carteira",
                        column: x => x.carteira_id,
                        principalSchema: "carteira",
                        principalTable: "carteira",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_alocacao_ideal_carteira_tipo",
                schema: "carteira",
                table: "alocacao_ideal",
                columns: new[] { "carteira_id", "tipo_ativo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_ativo_carteira_codigo",
                schema: "carteira",
                table: "ativo",
                columns: new[] { "carteira_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_carteira_usuario",
                schema: "carteira",
                table: "carteira",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ux_carteira_usuario_nome",
                schema: "carteira",
                table: "carteira",
                columns: new[] { "usuario_id", "nome" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_movimentacao_ativo_data",
                schema: "carteira",
                table: "movimentacao",
                columns: new[] { "ativo_id", "data" });

            migrationBuilder.CreateIndex(
                name: "ix_movimentacao_carteira_data",
                schema: "carteira",
                table: "movimentacao",
                columns: new[] { "carteira_id", "data" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "alocacao_ideal",
                schema: "carteira");

            migrationBuilder.DropTable(
                name: "movimentacao",
                schema: "carteira");

            migrationBuilder.DropTable(
                name: "ativo",
                schema: "carteira");

            migrationBuilder.DropTable(
                name: "carteira",
                schema: "carteira");
        }
    }
}
