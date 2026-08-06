using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OneZ.Core.Domain.Entidades;
using OneZ.SharedKernel.Modulos;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Core.Infra.Data.Persistencia;

/// <summary>
/// Dados de referência da plataforma: catálogo de módulos, permissões e feriados nacionais.
/// Executado na subida da API, antes de atender a primeira requisição.
/// </summary>
/// <remarks>
/// <b>Idempotente por construção</b> — compara com o que já existe e insere apenas a diferença.
/// Roda a cada inicialização de propósito: é assim que um módulo novo, ou uma permissão nova de
/// um módulo existente, entra no banco sem migration e sem script manual.
///
/// O catálogo vem dos próprios módulos, via <see cref="IModuloDaPlataforma"/>. O núcleo não
/// tem a string <c>"finance"</c> escrita em lugar nenhum.
/// </remarks>
public sealed class SemeadorDoNucleo(
    CoreDbContext contexto,
    IEnumerable<IModuloDaPlataforma> modulos,
    IRelogio relogio,
    ILogger<SemeadorDoNucleo> log)
{
    /// <summary>Janela de feriados semeada: cobre a janela de 12 meses do D-003 com folga.</summary>
    private const int AnosAFrente = 5;

    public async Task ExecutarAsync(CancellationToken cancelamento = default)
    {
        var novidades = 0;

        novidades += await SemearModulosAsync(cancelamento);
        novidades += await SemearPermissoesAsync(cancelamento);
        novidades += await SemearFeriadosAsync(cancelamento);

        if (novidades > 0)
        {
            await contexto.SaveChangesAsync(cancelamento);
            log.LogInformation("Semeadura do núcleo concluída: {Quantidade} registro(s) novo(s).", novidades);
        }
    }

    private async Task<int> SemearModulosAsync(CancellationToken cancelamento)
    {
        var existentes = await contexto.Modulos.ToDictionaryAsync(modulo => modulo.Codigo, cancelamento);
        var inseridos = 0;

        foreach (var manifesto in modulos)
        {
            if (existentes.ContainsKey(manifesto.Codigo))
            {
                continue;
            }

            contexto.Modulos.Add(Modulo.Criar(
                manifesto.Codigo,
                manifesto.Nome,
                manifesto.Descricao,
                manifesto.Versao));

            inseridos++;
        }

        return inseridos;
    }

    private async Task<int> SemearPermissoesAsync(CancellationToken cancelamento)
    {
        var existentes = await contexto.Permissoes
            .Select(permissao => permissao.Codigo)
            .ToListAsync(cancelamento);

        var conhecidas = existentes.ToHashSet();
        var inseridas = 0;

        foreach (var manifesto in modulos)
        {
            foreach (var codigo in manifesto.Permissoes.Where(codigo => conhecidas.Add(codigo)))
            {
                contexto.Permissoes.Add(Permissao.Criar(codigo, manifesto.Codigo, descricao: null));
                inseridas++;
            }
        }

        return inseridas;
    }

    /// <summary>
    /// O índice único de <c>feriado</c> inclui <c>codigo_localidade</c>, que é nulo em feriado
    /// nacional — e no Postgres nulo não colide com nulo. A idempotência aqui vem da comparação
    /// explícita com as datas já gravadas, não do índice.
    /// </summary>
    private async Task<int> SemearFeriadosAsync(CancellationToken cancelamento)
    {
        var anoInicial = relogio.Agora.Year;
        var anoFinal = anoInicial + AnosAFrente;

        var inicio = new DateOnly(anoInicial, 1, 1);
        var fim = new DateOnly(anoFinal, 12, 31);

        var jaGravados = (await contexto.Feriados
                .Where(feriado => feriado.Abrangencia == "Nacional")
                .Where(feriado => feriado.Data >= inicio && feriado.Data <= fim)
                .Select(feriado => feriado.Data)
                .ToListAsync(cancelamento))
            .ToHashSet();

        var inseridos = 0;

        for (var ano = anoInicial; ano <= anoFinal; ano++)
        {
            foreach (var (data, nome) in FeriadosNacionais.Do(ano))
            {
                if (!jaGravados.Add(data))
                {
                    continue;
                }

                contexto.Feriados.Add(Feriado.Nacional(data, nome));
                inseridos++;
            }
        }

        return inseridos;
    }
}
