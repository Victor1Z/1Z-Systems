namespace OneZ.SharedKernel.Tempo;

/// <summary>
/// Abstração de tempo. O motor de recorrência e o job diário de status dependem
/// dela para serem testáveis — regras de data são a parte mais arriscada do módulo
/// ([[02 - Motor de Recorrência]]) e não podem depender de <c>DateTime.Now</c>.
/// </summary>
public interface IRelogio
{
    DateTimeOffset Agora { get; }

    /// <summary>Data corrente no fuso do usuário — o job diário compara vencimentos por data, não por instante.</summary>
    DateOnly Hoje(TimeZoneInfo fusoDoUsuario);
}

public sealed class RelogioDoSistema : IRelogio
{
    public DateTimeOffset Agora => DateTimeOffset.UtcNow;

    public DateOnly Hoje(TimeZoneInfo fusoDoUsuario) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Agora, fusoDoUsuario).DateTime);
}
