using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OneZ.Core.Infra.Data.Persistencia.Migrations
{
    /// <summary>
    /// Troca do provedor de identidade: credencial, sessão e permissão saem do banco da aplicação
    /// e passam a viver no realm do Keycloak.
    /// </summary>
    /// <remarks>
    /// <b>O que some:</b> <c>sessao</c> (refresh token virou sessão do realm), <c>papel</c>,
    /// <c>permissao</c>, <c>papel_permissao</c> e <c>usuario_papel</c> (viraram client roles), e as
    /// colunas de identidade de <c>usuario</c> — nome, e-mail, hash de senha, status, fuso, idioma.
    /// O que sobra da tabela é a âncora de FK: <c>id</c> e <c>data_criacao</c>.
    ///
    /// <b>Sobre as linhas que já existem em <c>usuario</c>:</b> o <c>id</c> delas é um Guid gerado
    /// pela aplicação, e a partir daqui o <c>id</c> passa a ser o <c>sub</c> do Keycloak. As duas
    /// coisas nunca vão coincidir, então uma conta antiga não é reencontrada por nenhum login novo
    /// — ela e os dados de módulo pendurados nela ficam órfãos.
    ///
    /// Esta migration <b>não apaga nada disso</b>: descartar dado de usuário em migration é o tipo
    /// de decisão que não cabe a um script tomar sozinho. Como não há usuário real no projeto (só
    /// contas de teste), o caminho recomendado é recriar o banco de desenvolvimento — ver o README
    /// do backend, §Autenticação. Se houvesse dado a preservar, o passo faltante seria um
    /// <c>UPDATE</c> mapeando cada <c>id</c> antigo para o <c>sub</c> do usuário correspondente
    /// criado no realm.
    /// </remarks>
    public partial class AutenticacaoViaKeycloak : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "papel_permissao",
                schema: "core");

            migrationBuilder.DropTable(
                name: "sessao",
                schema: "core");

            migrationBuilder.DropTable(
                name: "usuario_papel",
                schema: "core");

            migrationBuilder.DropTable(
                name: "permissao",
                schema: "core");

            migrationBuilder.DropTable(
                name: "papel",
                schema: "core");

            migrationBuilder.DropIndex(
                name: "ux_usuario_email",
                schema: "core",
                table: "usuario");

            migrationBuilder.DropCheckConstraint(
                name: "ck_usuario_status",
                schema: "core",
                table: "usuario");

            migrationBuilder.DropColumn(
                name: "data_confirmacao_email",
                schema: "core",
                table: "usuario");

            migrationBuilder.DropColumn(
                name: "email",
                schema: "core",
                table: "usuario");

            migrationBuilder.DropColumn(
                name: "fuso_horario",
                schema: "core",
                table: "usuario");

            migrationBuilder.DropColumn(
                name: "idioma",
                schema: "core",
                table: "usuario");

            migrationBuilder.DropColumn(
                name: "nome",
                schema: "core",
                table: "usuario");

            migrationBuilder.DropColumn(
                name: "senha_hash",
                schema: "core",
                table: "usuario");

            migrationBuilder.DropColumn(
                name: "status",
                schema: "core",
                table: "usuario");

            migrationBuilder.AlterColumn<Guid>(
                name: "id",
                schema: "core",
                table: "usuario",
                type: "uuid",
                nullable: false,
                comment: "Claim `sub` do Keycloak. É o identificador do usuário na plataforma inteira.",
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "id",
                schema: "core",
                table: "usuario",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Claim `sub` do Keycloak. É o identificador do usuário na plataforma inteira.");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "data_confirmacao_email",
                schema: "core",
                table: "usuario",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "email",
                schema: "core",
                table: "usuario",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "fuso_horario",
                schema: "core",
                table: "usuario",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "idioma",
                schema: "core",
                table: "usuario",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "nome",
                schema: "core",
                table: "usuario",
                type: "character varying(160)",
                maxLength: 160,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "senha_hash",
                schema: "core",
                table: "usuario",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "status",
                schema: "core",
                table: "usuario",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "papel",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    descricao = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    do_sistema = table.Column<bool>(type: "boolean", nullable: false),
                    nome = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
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
                    descricao = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    modulo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permissao", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sessao",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    data_criacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    data_expiracao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    data_revogacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    dispositivo = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    endereco_ip = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    refresh_token_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    substituida_por_sessao_id = table.Column<Guid>(type: "uuid", nullable: true)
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
                name: "usuario_papel",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    papel_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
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

            migrationBuilder.CreateIndex(
                name: "ux_usuario_email",
                schema: "core",
                table: "usuario",
                column: "email",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_usuario_status",
                schema: "core",
                table: "usuario",
                sql: "\"status\" IN ('PendenteConfirmacao', 'Ativo', 'Inativo', 'Bloqueado')");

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
    }
}
