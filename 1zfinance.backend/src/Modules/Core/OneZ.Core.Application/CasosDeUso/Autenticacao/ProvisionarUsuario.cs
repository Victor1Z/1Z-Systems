using Microsoft.Extensions.Logging;
using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Repositorios;
using OneZ.SharedKernel.Modulos;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Core.Application.CasosDeUso.Autenticacao;

/// <summary>
/// <i>Just-in-time provisioning</i>: cria a âncora local do usuário no primeiro acesso
/// autenticado. Toma o lugar do antigo <c>CadastrarUsuario</c>.
/// </summary>
/// <remarks>
/// Quem cadastra o usuário é o Keycloak, e a API não fica sabendo — não há webhook nem
/// sincronização. O primeiro sinal que a aplicação recebe da existência de alguém é um token
/// válido chegando numa requisição, e é esse o gancho usado aqui.
///
/// Faz o mesmo que o cadastro fazia, menos identidade: cria a linha de <c>core.usuario</c>,
/// ativa os módulos disponíveis e manda cada módulo preparar os dados iniciais do usuário (no
/// Finance, as categorias padrão).
/// </remarks>
public sealed class ProvisionarUsuario(
    IRepositorioDeUsuarios usuarios,
    IRepositorioDeModulos modulos,
    IEnumerable<IModuloDaPlataforma> modulosDaPlataforma,
    IUnidadeDeTrabalhoCore unidadeDeTrabalho,
    IRelogio relogio,
    ILogger<ProvisionarUsuario> log)
{
    /// <param name="sub">Claim <c>sub</c> do token.</param>
    /// <returns><c>true</c> se a âncora foi criada agora; <c>false</c> se já existia.</returns>
    public async Task<bool> ExecutarAsync(Guid sub, CancellationToken cancelamento = default)
    {
        if (await usuarios.ExisteAsync(sub, cancelamento))
        {
            return false;
        }

        var agora = relogio.Agora;

        usuarios.Adicionar(Usuario.DeSub(sub, agora));

        await AtivarModulosDisponiveisAsync(sub, agora, cancelamento);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        // Só depois do commit do núcleo: os dados iniciais de cada módulo têm FK para
        // core.usuario e vivem em outro DbContext, portanto em outra transação.
        await PrepararModulosAsync(sub, cancelamento);

        log.LogInformation("Usuário {Sub} provisionado no primeiro acesso.", sub);

        return true;
    }

    /// <summary>
    /// Todo módulo publicado e liberado ao público entra ativo para o novo usuário. A tela de
    /// configurações permite desativar depois (princípio arquitetural nº 10).
    /// </summary>
    private async Task AtivarModulosDisponiveisAsync(Guid sub, DateTimeOffset agora, CancellationToken cancelamento)
    {
        var catalogo = await modulos.ListarParaUsuarioAsync(sub, cancelamento);

        foreach (var item in catalogo.Where(item => item.Modulo is { Ativo: true, DisponivelParaUsuarios: true }))
        {
            modulos.AdicionarVinculo(UsuarioModulo.Ativar(sub, item.Modulo.Id, agora));
        }
    }

    /// <summary>
    /// Dados iniciais de cada módulo (no Finance: as categorias padrão). Falha aqui não desfaz o
    /// provisionamento — a âncora existe e a conta é utilizável; a preparação é idempotente e
    /// pode ser repetida. Perder o acesso por causa de uma categoria seria o pior dos dois erros.
    /// </summary>
    private async Task PrepararModulosAsync(Guid sub, CancellationToken cancelamento)
    {
        foreach (var modulo in modulosDaPlataforma)
        {
            try
            {
                await modulo.PrepararUsuarioAsync(sub, cancelamento);
            }
            catch (Exception erro)
            {
                log.LogError(
                    erro,
                    "Falha ao preparar o módulo {Modulo} para o usuário {Sub}. A âncora foi criada.",
                    modulo.Codigo,
                    sub);
            }
        }
    }
}
