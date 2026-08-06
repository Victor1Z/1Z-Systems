using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace OneZ.Infra.CrossCutting.Persistencia.Convencoes;

/// <summary>
/// Converte os nomes gerados pelo EF Core para <c>snake_case</c>, o padrão do PostgreSQL
/// adotado em [[08 - Checklist de Modelagem do Banco]]. As classes C# permanecem em
/// <c>PascalCase</c> português (D-006); a tradução acontece só aqui.
///
/// Nomes de tabela NÃO são tocados: cada configuração declara o seu explicitamente em
/// <c>ToTable("conta", "finance")</c>, para o schema ficar visível no arquivo da entidade.
/// </summary>
public static class NomenclaturaSnakeCase
{
    public static void AplicarNomenclaturaSnakeCase(this ModelBuilder modelBuilder)
    {
        foreach (var entidade in modelBuilder.Model.GetEntityTypes())
        {
            var tabela = StoreObjectIdentifier.Create(entidade, StoreObjectType.Table);

            foreach (var propriedade in entidade.GetProperties())
            {
                var nomeAtual = tabela is null
                    ? propriedade.Name
                    : propriedade.GetColumnName(tabela.Value) ?? propriedade.Name;

                propriedade.SetColumnName(ParaSnakeCase(nomeAtual));
            }

            foreach (var chave in entidade.GetKeys())
            {
                chave.SetName(ParaSnakeCase(chave.GetName()!));
            }

            foreach (var chaveEstrangeira in entidade.GetForeignKeys())
            {
                chaveEstrangeira.SetConstraintName(ParaSnakeCase(chaveEstrangeira.GetConstraintName()!));
            }

            foreach (var indice in entidade.GetIndexes())
            {
                indice.SetDatabaseName(ParaSnakeCase(indice.GetDatabaseName()!));
            }
        }
    }

    /// <summary>
    /// <c>UsuarioResponsavelExclusaoId</c> → <c>usuario_responsavel_exclusao_id</c>.
    /// Trata siglas coladas (<c>CPFDoTitular</c> → <c>cpf_do_titular</c>) para não gerar
    /// um sublinhado por letra maiúscula.
    /// </summary>
    public static string ParaSnakeCase(string nome)
    {
        if (string.IsNullOrEmpty(nome))
        {
            return nome;
        }

        var construtor = new StringBuilder(nome.Length + 8);

        for (var i = 0; i < nome.Length; i++)
        {
            var atual = nome[i];

            if (atual == '_')
            {
                construtor.Append('_');
                continue;
            }

            var precisaSeparador =
                char.IsUpper(atual) &&
                i > 0 &&
                nome[i - 1] != '_' &&
                (!char.IsUpper(nome[i - 1]) || (i + 1 < nome.Length && char.IsLower(nome[i + 1])));

            if (precisaSeparador)
            {
                construtor.Append('_');
            }

            construtor.Append(char.ToLowerInvariant(atual));
        }

        return construtor.ToString();
    }
}
