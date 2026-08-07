using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OneZ.Finance.Infra.Data.Persistencia.Migrations
{
    /// <summary>
    /// Cria a categoria de receita <c>Reembolsos</c> para quem já tinha conta antes dela existir.
    /// </summary>
    /// <remarks>
    /// <b>Por que uma migration de dados, e não o semeador.</b> <c>ManifestoDoFinance.PrepararUsuarioAsync</c>
    /// é idempotente por "este usuário já tem categoria" — de propósito: fosse incremental por
    /// nome, ele recriaria toda categoria padrão que o usuário apagou de propósito, todo acesso.
    /// A consequência é que categoria acrescentada à árvore padrão nunca alcança quem já se
    /// cadastrou, e alcançar essa gente uma vez é exatamente o que migration existe para fazer.
    ///
    /// <c>Reembolsos</c> deixou de ser opcional com a importação de extratos: é onde o Pix
    /// recebido de terceiro cai por padrão, para não inflar o indicador de renda do dashboard com
    /// dinheiro que só passou pela conta. Sem a categoria, a regra global não resolve nome nenhum
    /// e a linha chega à prévia sem classificação — funciona, mas joga no usuário um trabalho que
    /// a funcionalidade existe para evitar.
    ///
    /// Idempotente pelo <c>NOT EXISTS</c>: rodar de novo não duplica. Respeita quem já tem uma
    /// categoria com esse nome, inclusive de despesa — nesse caso não cria, e a regra global
    /// simplesmente não sugere categoria, que é o comportamento seguro.
    /// </remarks>
    public partial class CategoriaReembolsosParaUsuariosExistentes : Migration
    {
        /// <summary>Mesma cor de "Lazer" na paleta categórica — ver <c>CategoriasPadrao</c>.</summary>
        private const string Cor = "#e87ba4";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                $"""
                INSERT INTO finance.categoria (id, usuario_id, categoria_pai_id, nome, tipo_categoria, cor, icone, ativa)
                SELECT gen_random_uuid(), usuario.id, NULL, 'Reembolsos', 'Receita', '{Cor}', NULL, true
                FROM core.usuario AS usuario
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM finance.categoria AS categoria
                    WHERE categoria.usuario_id = usuario.id
                      AND categoria.nome = 'Reembolsos'
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Só remove a categoria que continua sem uso. Apagar uma já referenciada por
            // lançamento deixaria transação sem classificação — e a FK com RESTRICT rejeitaria o
            // DELETE de qualquer forma, derrubando o rollback inteiro por causa de uma linha.
            migrationBuilder.Sql(
                """
                DELETE FROM finance.categoria AS categoria
                WHERE categoria.nome = 'Reembolsos'
                  AND categoria.tipo_categoria = 'Receita'
                  AND NOT EXISTS (
                      SELECT 1 FROM finance.transacao AS transacao
                      WHERE transacao.categoria_id = categoria.id
                  )
                  AND NOT EXISTS (
                      SELECT 1 FROM finance.regra_de_importacao AS regra
                      WHERE regra.categoria_id = categoria.id
                  );
                """);
        }
    }
}
