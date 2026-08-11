using Microsoft.EntityFrameworkCore;
using OneZ.Core.Domain.Entidades;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;
using OneZ.SharedKernel.Preferencias;

namespace OneZ.Core.Infra.Data.Persistencia;

/// <summary>
/// Implementação de <see cref="IPreferenciasDoUsuario"/> sobre <c>core.preferencia_usuario</c>.
/// </summary>
/// <remarks>
/// Contraparte de <see cref="CalendarioDeFeriadosDoNucleo"/>: é assim que um módulo grava
/// preferência sem tocar em tabela do núcleo. Registrada pelo <c>.Ioc</c> do Core.
///
/// Sempre no escopo do usuário autenticado — a chave é o par <c>(usuario, chave)</c>, e um módulo
/// não escolhe de quem é a preferência que está lendo.
/// </remarks>
public sealed class PreferenciasDoNucleo(CoreDbContext contexto, IUsuarioAtual usuarioAtual)
    : IPreferenciasDoUsuario
{
    public async Task<string?> ObterAsync(string chave, CancellationToken cancelamento = default)
    {
        var usuarioId = ExigirUsuario();

        return await contexto.PreferenciasDeUsuario
            .Where(preferencia => preferencia.UsuarioId == usuarioId && preferencia.Chave == chave)
            .Select(preferencia => preferencia.Valor)
            .FirstOrDefaultAsync(cancelamento);
    }

    public async Task DefinirAsync(string chave, string? valor, CancellationToken cancelamento = default)
    {
        var usuarioId = ExigirUsuario();

        var existente = await contexto.PreferenciasDeUsuario
            .FirstOrDefaultAsync(
                preferencia => preferencia.UsuarioId == usuarioId && preferencia.Chave == chave,
                cancelamento);

        if (existente is null)
        {
            contexto.PreferenciasDeUsuario.Add(PreferenciaUsuario.Criar(usuarioId, chave, valor));
        }
        else
        {
            existente.Definir(valor);
        }

        await contexto.SaveChangesAsync(cancelamento);
    }

    private Guid ExigirUsuario() =>
        usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");
}
