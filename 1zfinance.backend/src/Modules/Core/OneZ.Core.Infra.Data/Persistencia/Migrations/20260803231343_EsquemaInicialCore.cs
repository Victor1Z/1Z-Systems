using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OneZ.Core.Infra.Data.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class EsquemaInicialCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "core");

            migrationBuilder.CreateTable(
                name: "feriado",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    data = table.Column<DateOnly>(type: "date", nullable: false),
                    nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    abrangencia = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    codigo_localidade = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_feriado", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "modulo",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    nome = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    descricao = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    icone = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    versao = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false),
                    disponivel_para_usuarios = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_modulo", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "papel",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    descricao = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    do_sistema = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_papel", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "permissao",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    modulo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    descricao = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permissao", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "usuario",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    senha_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    fuso_horario = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    idioma = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    data_criacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    data_confirmacao_email = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario", x => x.id);
                    table.CheckConstraint("ck_usuario_status", "\"status\" IN ('PendenteConfirmacao', 'Ativo', 'Inativo', 'Bloqueado')");
                });

            migrationBuilder.CreateTable(
                name: "papel_permissao",
                schema: "core",
                columns: table => new
                {
                    papel_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permissao_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_papel_permissao", x => new { x.papel_id, x.permissao_id });
                    table.ForeignKey(
                        name: "fk_papel_permissao_papel_papel_id",
                        column: x => x.papel_id,
                        principalSchema: "core",
                        principalTable: "papel",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_papel_permissao_permissao_permissao_id",
                        column: x => x.permissao_id,
                        principalSchema: "core",
                        principalTable: "permissao",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "arquivo",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    modulo_origem = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    entidade_origem = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    entidade_id = table.Column<Guid>(type: "uuid", nullable: true),
                    nome_original = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    tipo_conteudo = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    tamanho = table.Column<long>(type: "bigint", nullable: false),
                    local_armazenamento = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    data_criacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_arquivo", x => x.id);
                    table.ForeignKey(
                        name: "fk_arquivo_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "log_auditoria",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modulo_origem = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    entidade = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    entidade_id = table.Column<Guid>(type: "uuid", nullable: false),
                    operacao = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    valor_anterior = table.Column<string>(type: "jsonb", nullable: true),
                    valor_posterior = table.Column<string>(type: "jsonb", nullable: true),
                    endereco_ip = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    dispositivo = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    data_operacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_log_auditoria", x => x.id);
                    table.CheckConstraint("ck_log_auditoria_operacao", "\"operacao\" IN ('Criacao', 'Alteracao', 'Exclusao', 'Restauracao', 'Acesso')");
                    table.ForeignKey(
                        name: "fk_log_auditoria_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "notificacao",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    modulo_origem = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    tipo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    titulo = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    mensagem = table.Column<string>(type: "text", nullable: false),
                    link = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    lida = table.Column<bool>(type: "boolean", nullable: false),
                    data_leitura = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    data_criacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notificacao", x => x.id);
                    table.ForeignKey(
                        name: "fk_notificacao_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "preferencia_usuario",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    chave = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    valor = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_preferencia_usuario", x => x.id);
                    table.ForeignKey(
                        name: "fk_preferencia_usuario_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sessao",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    refresh_token_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    data_criacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    data_expiracao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    data_revogacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    substituida_por_sessao_id = table.Column<Guid>(type: "uuid", nullable: true),
                    endereco_ip = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    dispositivo = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sessao", x => x.id);
                    table.ForeignKey(
                        name: "fk_sessao_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_modulo",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    modulo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false),
                    configuracoes_json = table.Column<string>(type: "jsonb", nullable: true),
                    data_ativacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    data_desativacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_modulo", x => x.id);
                    table.ForeignKey(
                        name: "fk_usuario_modulo_modulo_modulo_id",
                        column: x => x.modulo_id,
                        principalSchema: "core",
                        principalTable: "modulo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_usuario_modulo_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_papel",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    papel_id = table.Column<Guid>(type: "uuid", nullable: false),
                    concedido_por_usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                    data_concessao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_papel", x => x.id);
                    table.ForeignKey(
                        name: "fk_usuario_papel_papel_papel_id",
                        column: x => x.papel_id,
                        principalSchema: "core",
                        principalTable: "papel",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_usuario_papel_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "core",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_arquivo_entidade_origem",
                schema: "core",
                table: "arquivo",
                columns: new[] { "entidade_origem", "entidade_id" });

            migrationBuilder.CreateIndex(
                name: "ix_arquivo_usuario_id",
                schema: "core",
                table: "arquivo",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_feriado_data",
                schema: "core",
                table: "feriado",
                columns: new[] { "data", "abrangencia" });

            migrationBuilder.CreateIndex(
                name: "ux_feriado_data_abrangencia",
                schema: "core",
                table: "feriado",
                columns: new[] { "data", "abrangencia", "codigo_localidade" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_log_auditoria_entidade",
                schema: "core",
                table: "log_auditoria",
                columns: new[] { "entidade", "entidade_id" });

            migrationBuilder.CreateIndex(
                name: "ix_log_auditoria_usuario_data",
                schema: "core",
                table: "log_auditoria",
                columns: new[] { "usuario_id", "data_operacao" });

            migrationBuilder.CreateIndex(
                name: "ux_modulo_codigo",
                schema: "core",
                table: "modulo",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_notificacao_usuario_nao_lida",
                schema: "core",
                table: "notificacao",
                columns: new[] { "usuario_id", "lida", "data_criacao" });

            migrationBuilder.CreateIndex(
                name: "ux_papel_nome",
                schema: "core",
                table: "papel",
                column: "nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_papel_permissao_permissao_id",
                schema: "core",
                table: "papel_permissao",
                column: "permissao_id");

            migrationBuilder.CreateIndex(
                name: "ux_permissao_codigo",
                schema: "core",
                table: "permissao",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_preferencia_usuario_chave",
                schema: "core",
                table: "preferencia_usuario",
                columns: new[] { "usuario_id", "chave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sessao_usuario_expiracao",
                schema: "core",
                table: "sessao",
                columns: new[] { "usuario_id", "data_expiracao" });

            migrationBuilder.CreateIndex(
                name: "ux_sessao_refresh_token",
                schema: "core",
                table: "sessao",
                column: "refresh_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_usuario_email",
                schema: "core",
                table: "usuario",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuario_modulo_modulo_id",
                schema: "core",
                table: "usuario_modulo",
                column: "modulo_id");

            migrationBuilder.CreateIndex(
                name: "ux_usuario_modulo",
                schema: "core",
                table: "usuario_modulo",
                columns: new[] { "usuario_id", "modulo_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuario_papel_papel_id",
                schema: "core",
                table: "usuario_papel",
                column: "papel_id");

            migrationBuilder.CreateIndex(
                name: "ux_usuario_papel",
                schema: "core",
                table: "usuario_papel",
                columns: new[] { "usuario_id", "papel_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "arquivo",
                schema: "core");

            migrationBuilder.DropTable(
                name: "feriado",
                schema: "core");

            migrationBuilder.DropTable(
                name: "log_auditoria",
                schema: "core");

            migrationBuilder.DropTable(
                name: "notificacao",
                schema: "core");

            migrationBuilder.DropTable(
                name: "papel_permissao",
                schema: "core");

            migrationBuilder.DropTable(
                name: "preferencia_usuario",
                schema: "core");

            migrationBuilder.DropTable(
                name: "sessao",
                schema: "core");

            migrationBuilder.DropTable(
                name: "usuario_modulo",
                schema: "core");

            migrationBuilder.DropTable(
                name: "usuario_papel",
                schema: "core");

            migrationBuilder.DropTable(
                name: "permissao",
                schema: "core");

            migrationBuilder.DropTable(
                name: "modulo",
                schema: "core");

            migrationBuilder.DropTable(
                name: "papel",
                schema: "core");

            migrationBuilder.DropTable(
                name: "usuario",
                schema: "core");
        }
    }
}
