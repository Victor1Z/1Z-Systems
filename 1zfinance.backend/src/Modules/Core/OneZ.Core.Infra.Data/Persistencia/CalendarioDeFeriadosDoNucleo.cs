using Microsoft.EntityFrameworkCore;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Core.Infra.Data.Persistencia;

/// <summary>
/// Implementação de <see cref="ICalendarioDeFeriados"/> sobre <c>core.feriado</c>.
/// </summary>
/// <remarks>
/// É por aqui que o motor de recorrência do Finance consulta feriados sem tocar em tabela de
/// outro módulo: o Finance depende da interface no SharedKernel, e é o <c>.Ioc</c> do Core que
/// registra esta classe.
/// </remarks>
public sealed class CalendarioDeFeriadosDoNucleo(CoreDbContext contexto) : ICalendarioDeFeriados
{
    public async Task<IReadOnlySet<DateOnly>> ObterFeriadosAsync(
        DateOnly inicio,
        DateOnly fim,
        CancellationToken cancelamento = default)
    {
        var datas = await contexto.Feriados
            .Where(feriado => feriado.Abrangencia == "Nacional")
            .Where(feriado => feriado.Data >= inicio && feriado.Data <= fim)
            .Select(feriado => feriado.Data)
            .ToListAsync(cancelamento);

        return datas.ToHashSet();
    }
}
