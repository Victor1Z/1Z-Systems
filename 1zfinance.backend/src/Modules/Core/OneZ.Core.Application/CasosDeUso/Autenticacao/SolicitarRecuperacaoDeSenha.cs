using Microsoft.Extensions.Logging;
using OneZ.Core.Domain.Repositorios;

namespace OneZ.Core.Application.CasosDeUso.Autenticacao;

/// <summary>
/// <c>POST /api/v1/core/senha/recuperacao</c> — pedido de redefinição de senha.
/// </summary>
/// <remarks>
/// <b>Parcial por dependência externa:</b> não há serviço de envio de e-mail decidido no
/// projeto, então nenhuma mensagem sai daqui. O que já está implementado é o comportamento
/// que não pode mudar depois: <b>resposta idêntica</b> exista ou não o e-mail, para a tela
/// não virar verificador de cadastro. Quando o envio entrar, é só preencher o meio.
/// </remarks>
public sealed class SolicitarRecuperacaoDeSenha(
    IRepositorioDeUsuarios usuarios,
    ILogger<SolicitarRecuperacaoDeSenha> log)
{
    public async Task ExecutarAsync(string email, CancellationToken cancelamento = default)
    {
        var usuario = await usuarios.ObterPorEmailAsync(
            email.Trim().ToLowerInvariant(),
            cancelamento);

        if (usuario is null)
        {
            return;
        }

        log.LogInformation(
            "Recuperação de senha solicitada para o usuário {UsuarioId}. Envio de e-mail ainda não implementado.",
            usuario.Id);
    }
}
