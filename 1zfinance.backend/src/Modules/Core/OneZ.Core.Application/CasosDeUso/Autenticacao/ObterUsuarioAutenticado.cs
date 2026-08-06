using OneZ.Core.Application.Contratos;
using OneZ.Core.Domain.Repositorios;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Core.Application.CasosDeUso.Autenticacao;

/// <summary>
/// <c>GET /api/v1/core/usuarios/eu</c> — o perfil de quem está autenticado.
/// </summary>
public sealed class ObterUsuarioAutenticado(
    IRepositorioDeUsuarios usuarios,
    IUsuarioAtual usuarioAtual)
{
    public async Task<UsuarioResposta> ExecutarAsync(CancellationToken cancelamento = default)
    {
        // Chegar aqui sem usuário significa endpoint sem [Authorize] — bug de pipeline, não
        // entrada inválida do cliente.
        var id = usuarioAtual.Id
            ?? throw new ExcecaoDeSessaoInvalida();

        var usuario = await usuarios.ObterPorIdAsync(id, cancelamento)
            ?? throw ExcecaoDeRecursoNaoEncontrado.De("Usuário");

        return UsuarioResposta.De(usuario);
    }
}
