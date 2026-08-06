namespace OneZ.Core.Infra.Data.Persistencia;

/// <summary>
/// Calendário nacional brasileiro calculado, e não digitado.
/// </summary>
/// <remarks>
/// Fecha na prática a lacuna nº 1 do README ("a tabela existe, a fonte de dados não foi
/// decidida"): a fonte é este cálculo, sem dependência externa nem manutenção anual.
///
/// Os móveis derivam todos da Páscoa (algoritmo de Meeus/Butcher para o calendário gregoriano).
/// Carnaval e Corpus Christi não são feriado nacional por lei — são ponto facultativo — mas
/// entram porque a pergunta que o motor de recorrência faz é <b>"o banco compensa neste dia?"</b>,
/// e nesses dois não compensa. Uma regra <c>Antecipar</c>/<c>Adiar</c> que os ignorasse
/// produziria vencimento em dia sem movimentação bancária.
/// </remarks>
public static class FeriadosNacionais
{
    public static IReadOnlyList<(DateOnly Data, string Nome)> Do(int ano)
    {
        var pascoa = CalcularPascoa(ano);

        return
        [
            (new DateOnly(ano, 1, 1), "Confraternização Universal"),
            (pascoa.AddDays(-48), "Carnaval (segunda)"),
            (pascoa.AddDays(-47), "Carnaval (terça)"),
            (pascoa.AddDays(-2), "Sexta-feira Santa"),
            (new DateOnly(ano, 4, 21), "Tiradentes"),
            (new DateOnly(ano, 5, 1), "Dia do Trabalho"),
            (pascoa.AddDays(60), "Corpus Christi"),
            (new DateOnly(ano, 9, 7), "Independência do Brasil"),
            (new DateOnly(ano, 10, 12), "Nossa Senhora Aparecida"),
            (new DateOnly(ano, 11, 2), "Finados"),
            (new DateOnly(ano, 11, 15), "Proclamação da República"),
            // Nacional desde a Lei 14.759/2023.
            (new DateOnly(ano, 11, 20), "Consciência Negra"),
            (new DateOnly(ano, 12, 25), "Natal"),
        ];
    }

    /// <summary>Domingo de Páscoa pelo algoritmo de Meeus/Butcher (calendário gregoriano).</summary>
    private static DateOnly CalcularPascoa(int ano)
    {
        var a = ano % 19;
        var b = ano / 100;
        var c = ano % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = ((19 * a) + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + (2 * e) + (2 * i) - h - k) % 7;
        var m = (a + (11 * h) + (22 * l)) / 451;

        var mes = (h + l - (7 * m) + 114) / 31;
        var dia = ((h + l - (7 * m) + 114) % 31) + 1;

        return new DateOnly(ano, mes, dia);
    }
}
