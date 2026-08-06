using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Infra.Data.Persistencia.Referencias;
using OneZ.Infra.CrossCutting.Persistencia;

namespace OneZ.Finance.Infra.Data.Persistencia.Configuracoes;

public class CategoriaConfiguracao : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> construtor)
    {
        construtor.ToTable("categoria", FinanceDbContext.Schema, tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_categoria_tipo",
                EnumComoTexto.ExpressaoCheck<TipoCategoria>(nameof(Categoria.TipoCategoria)));

            // Cor em hexadecimal com #, ex. #2a78d6 — o frontend usa direto no gráfico.
            tabela.HasCheckConstraint(
                "ck_categoria_cor_hex",
                "cor IS NULL OR cor ~ '^#[0-9A-Fa-f]{6}$'");
        });

        construtor.HasKey(categoria => categoria.Id);

        construtor.Property(categoria => categoria.Nome)
            .HasMaxLength(80)
            .IsRequired();

        construtor.Property(categoria => categoria.TipoCategoria).ComoTexto(20);

        construtor.Property(categoria => categoria.Cor)
            .HasMaxLength(7);

        construtor.Property(categoria => categoria.Icone)
            .HasMaxLength(60);

        construtor.Property(categoria => categoria.Ativa)
            .HasDefaultValue(true);

        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(categoria => categoria.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_categoria_usuario");

        // Auto-relacionamento da hierarquia. Restrict: apagar uma categoria pai não pode
        // levar as subcategorias (e as transações que dependem delas) junto.
        construtor.HasOne(categoria => categoria.CategoriaPai)
            .WithMany(categoria => categoria.Filhas)
            .HasForeignKey(categoria => categoria.CategoriaPaiId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_categoria_categoria_pai");

        // Índice pedido no checklist: monta a árvore de categorias em uma consulta só.
        construtor.HasIndex(categoria => new { categoria.UsuarioId, categoria.CategoriaPaiId })
            .HasDatabaseName("ix_categoria_usuario_pai");

        construtor.Ignore(categoria => categoria.Eventos);
    }
}
