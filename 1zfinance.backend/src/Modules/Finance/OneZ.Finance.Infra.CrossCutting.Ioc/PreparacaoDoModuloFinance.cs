using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OneZ.Finance.Infra.Data.Persistencia;

namespace OneZ.Finance.Infra.CrossCutting.Ioc;

/// <summary>
/// Preparação do schema <c>finance</c>. Ver <c>PreparacaoDoModuloCore</c> — inclusive a nota de
/// que o Core precisa ser preparado primeiro, por causa da FK para <c>core.usuario</c>.
/// </summary>
public static class PreparacaoDoModuloFinance
{
    public static async Task PrepararAsync(
        IServiceProvider provedor,
        bool aplicarMigrations,
        CancellationToken cancelamento = default)
    {
        if (!aplicarMigrations)
        {
            return;
        }

        await using var escopo = provedor.CreateAsyncScope();

        var contexto = escopo.ServiceProvider.GetRequiredService<FinanceDbContext>();

        await contexto.Database.MigrateAsync(cancelamento);

        await SemearRegrasGlobaisAsync(contexto, cancelamento);
    }

    /// <summary>
    /// Semeia o catálogo de fábrica de <c>finance.regra_de_importacao</c> (<c>usuario_id</c> nulo).
    /// </summary>
    /// <remarks>
    /// Roda a cada subida e é <b>idempotente por padrão</b>, não por "a tabela está vazia":
    /// compara o que já existe e insere só o que falta. A diferença importa — com a checagem
    /// ingênua, acrescentar um padrão novo ao catálogo nunca chegaria a quem já tem a tabela
    /// populada, e o catálogo cresceria só para instalação nova.
    ///
    /// Regra global que o usuário desativou ou que foi retirada do catálogo <b>não</b> é mexida:
    /// este método só insere. Remover padrão obsoleto é trabalho de migration, com decisão
    /// explícita, e não de um seed que roda toda vez que a aplicação sobe.
    ///
    /// Regras <b>do usuário</b> não passam por aqui: nascem na tela de prévia e são dele.
    /// </remarks>
    private static async Task SemearRegrasGlobaisAsync(
        FinanceDbContext contexto,
        CancellationToken cancelamento)
    {
        var existentes = await contexto.RegrasDeImportacao
            .Where(regra => regra.UsuarioId == null)
            .Select(regra => new { regra.Padrao, regra.TipoCorrespondencia })
            .ToListAsync(cancelamento);

        var jaGravadas = existentes
            .Select(regra => (regra.Padrao, regra.TipoCorrespondencia))
            .ToHashSet();

        var faltantes = RegrasGlobaisDeImportacao.Montar()
            .Where(regra => !jaGravadas.Contains((regra.Padrao, regra.TipoCorrespondencia)))
            .ToList();

        if (faltantes.Count == 0)
        {
            return;
        }

        contexto.RegrasDeImportacao.AddRange(faltantes);

        await contexto.SaveChangesAsync(cancelamento);
    }
}
