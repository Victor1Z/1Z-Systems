using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OneZ.Infra.CrossCutting.Persistencia.Convencoes;

namespace OneZ.Infra.CrossCutting.Persistencia;

/// <summary>
/// Enums do domínio viram <c>varchar</c> + <c>CHECK</c>, não <c>ENUM</c> nativo do Postgres
/// (decisão registrada no §"Antes de começar" de [[08 - Checklist de Modelagem do Banco]]:
/// adicionar um valor novo passa a ser uma migration trivial).
///
/// O valor gravado é o **nome do enum em PascalCase** — exatamente a string que a API
/// devolve e que o frontend já tipa em <c>src/modules/finance/types/index.ts</c>
/// (<c>'Receita' | 'Despesa' | …</c>). Um único vocabulário entre banco, C# e JSON,
/// sem camada de tradução para desalinhar.
/// </summary>
public static class EnumComoTexto
{
    public static PropertyBuilder<TEnum> ComoTexto<TEnum>(
        this PropertyBuilder<TEnum> propriedade,
        int tamanhoMaximo = 30)
        where TEnum : struct, Enum
    {
        return propriedade
            .HasConversion(new EnumToStringConverter<TEnum>())
            .HasMaxLength(tamanhoMaximo);
    }

    public static PropertyBuilder<TEnum?> ComoTexto<TEnum>(
        this PropertyBuilder<TEnum?> propriedade,
        int tamanhoMaximo = 30)
        where TEnum : struct, Enum
    {
        return propriedade
            .HasConversion(new EnumToStringConverter<TEnum>())
            .HasMaxLength(tamanhoMaximo);
    }

    /// <summary>
    /// Monta a expressão SQL do <c>CHECK</c> a partir dos valores declarados no enum C#.
    /// Se alguém adicionar um valor no enum e esquecer da migration, o teste de integração
    /// que compara modelo × banco acusa — o CHECK deixa de bater.
    /// </summary>
    public static string ExpressaoCheck<TEnum>(string nomeDaColuna, bool aceitaNulo = false)
        where TEnum : struct, Enum
    {
        var coluna = $"\"{NomenclaturaSnakeCase.ParaSnakeCase(nomeDaColuna)}\"";
        var valores = string.Join(", ", Enum.GetNames<TEnum>().Select(nome => $"'{nome}'"));
        var expressao = $"{coluna} IN ({valores})";

        return aceitaNulo ? $"{coluna} IS NULL OR {expressao}" : expressao;
    }
}
