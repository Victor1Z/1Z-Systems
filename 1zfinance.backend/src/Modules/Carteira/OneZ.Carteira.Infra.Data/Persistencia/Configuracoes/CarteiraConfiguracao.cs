using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Infra.Data.Persistencia.Referencias;

namespace OneZ.Carteira.Infra.Data.Persistencia.Configuracoes;

public class CarteiraConfiguracao : IEntityTypeConfiguration<CarteiraDeInvestimentos>
{
    public void Configure(EntityTypeBuilder<CarteiraDeInvestimentos> construtor)
    {
        // A tabela é `carteira.carteira` mesmo com a classe chamando-se
        // CarteiraDeInvestimentos — ver a nota de colisão de nome na entidade.
        construtor.ToTable("carteira", CarteiraDbContext.Schema);

        construtor.HasKey(carteira => carteira.Id);

        construtor.Property(carteira => carteira.Nome)
            .HasMaxLength(120)
            .IsRequired();

        construtor.Property(carteira => carteira.Descricao)
            .HasMaxLength(500);

        construtor.Property(carteira => carteira.Ativa)
            .HasDefaultValue(true);

        // FK real para core.usuario, sem navegação no domínio — ver ReferenciasDoNucleo.
        construtor.HasOne<UsuarioExterno>()
            .WithMany()
            .HasForeignKey(carteira => carteira.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_carteira_usuario");

        construtor.HasIndex(carteira => carteira.UsuarioId)
            .HasDatabaseName("ix_carteira_usuario");

        // Dois cadastros com o mesmo nome tornariam o seletor de carteira inútil — é por nome que
        // o usuário distingue uma da outra na tela.
        construtor.HasIndex(carteira => new { carteira.UsuarioId, carteira.Nome })
            .IsUnique()
            .HasDatabaseName("ux_carteira_usuario_nome");

        construtor.Ignore(carteira => carteira.Eventos);
    }
}
