using OneZ.SharedKernel.Entidades;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.feriado</c> — calendário de feriados nacionais. Exigido por <b>D-007</b>, que trouxe
/// feriados para dentro do MVP: sem esta tabela, "salário todo último dia útil do mês" não
/// funciona e a regra <c>Antecipar</c>/<c>Adiar</c> do motor de recorrência fica incompleta.
/// </summary>
/// <remarks>
/// Fica em <c>core</c> e não em <c>finance</c> porque 1Z Tasks e 1Z Calendar vão precisar do
/// mesmo calendário — é dado de referência da plataforma, não do módulo financeiro.
///
/// Escopo estadual/municipal está fora (decisão do D-007), mas <see cref="Abrangencia"/> já
/// existe para não precisar de migration quando entrar.
///
/// Gap aberto por D-007 e ainda não resolvido: a <b>origem</b> desses dados (tabela mantida
/// à mão, biblioteca ou API externa). Ver README §Lacunas.
/// </remarks>
public class Feriado : EntidadeBase
{
    private Feriado() { }

    public DateOnly Data { get; private set; }

    public string Nome { get; private set; } = null!;

    /// <summary>Hoje sempre <c>Nacional</c>. Reservado para <c>Estadual</c>/<c>Municipal</c>.</summary>
    public string Abrangencia { get; private set; } = "Nacional";

    /// <summary>Código IBGE da UF ou do município quando a abrangência não for nacional.</summary>
    public string? CodigoLocalidade { get; private set; }

    public static Feriado Nacional(DateOnly data, string nome) => new()
    {
        Data = data,
        Nome = nome,
        Abrangencia = "Nacional",
    };
}
