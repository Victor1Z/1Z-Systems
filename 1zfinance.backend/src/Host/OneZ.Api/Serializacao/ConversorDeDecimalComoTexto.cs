using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OneZ.Api.Serializacao;

/// <summary>
/// Serializa todo <c>decimal</c> como <b>string</b> no JSON: <c>"1500.00"</c>, não <c>1500.00</c>.
/// </summary>
/// <remarks>
/// É a ponta da <b>D-014</b> ("ponto flutuante proibido em valor monetário") no transporte. O
/// frontend tipa <c>Decimal = string</c> exatamente por isso — número JSON é IEEE 754 de dupla
/// precisão, e uma vez que o valor passa por <c>double</c> o arredondamento já aconteceu.
///
/// A leitura aceita string <b>e</b> número: o payload do frontend manda string, mas ferramenta de
/// teste e cliente HTTP escrito à mão mandam número, e rejeitar isso não protegeria nada.
/// Sempre com <see cref="CultureInfo.InvariantCulture"/> — vírgula decimal em JSON não existe.
/// </remarks>
public sealed class ConversorDeDecimalComoTexto : JsonConverter<decimal>
{
    public override decimal Read(ref Utf8JsonReader leitor, Type tipo, JsonSerializerOptions opcoes) =>
        leitor.TokenType switch
        {
            JsonTokenType.String => Interpretar(leitor.GetString()),
            JsonTokenType.Number => leitor.GetDecimal(),
            _ => throw new JsonException($"Esperado valor monetário como texto ou número, veio {leitor.TokenType}."),
        };

    public override void Write(Utf8JsonWriter escritor, decimal valor, JsonSerializerOptions opcoes) =>
        // "F2" e não ToString(): o frontend formata a partir do texto e espera as duas casas
        // sempre presentes, como DECIMAL(18,2) no banco.
        escritor.WriteStringValue(valor.ToString("F2", CultureInfo.InvariantCulture));

    /// <summary>Chave de dicionário com valor monetário — raro, mas o contrato tem de ser o mesmo.</summary>
    public override decimal ReadAsPropertyName(ref Utf8JsonReader leitor, Type tipo, JsonSerializerOptions opcoes) =>
        Interpretar(leitor.GetString());

    public override void WriteAsPropertyName(Utf8JsonWriter escritor, decimal valor, JsonSerializerOptions opcoes) =>
        escritor.WritePropertyName(valor.ToString("F2", CultureInfo.InvariantCulture));

    private static decimal Interpretar(string? texto) =>
        decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out var valor)
            ? valor
            : throw new JsonException($"Valor monetário inválido: '{texto}'.");
}

/// <summary>
/// Mesmo contrato para <c>decimal?</c>. Um conversor separado é necessário porque
/// <c>JsonConverter&lt;decimal&gt;</c> não cobre o tipo anulável.
/// </summary>
public sealed class ConversorDeDecimalAnulavelComoTexto : JsonConverter<decimal?>
{
    private static readonly ConversorDeDecimalComoTexto Interno = new();

    public override decimal? Read(ref Utf8JsonReader leitor, Type tipo, JsonSerializerOptions opcoes) =>
        leitor.TokenType == JsonTokenType.Null ? null : Interno.Read(ref leitor, tipo, opcoes);

    public override void Write(Utf8JsonWriter escritor, decimal? valor, JsonSerializerOptions opcoes)
    {
        if (valor is null)
        {
            escritor.WriteNullValue();
            return;
        }

        Interno.Write(escritor, valor.Value, opcoes);
    }
}
