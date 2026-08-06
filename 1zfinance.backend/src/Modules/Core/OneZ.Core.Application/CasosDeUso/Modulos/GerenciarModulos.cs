using OneZ.Core.Application.Contratos;
using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Repositorios;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Core.Application.CasosDeUso.Modulos;

/// <summary>
/// <c>GET /api/v1/core/modulos</c> — catálogo com o estado de ativação do usuário. É a
/// consulta que monta o menu lateral e decide quais rotas o frontend registra.
/// </summary>
public sealed class ListarModulosDoUsuario(
    IRepositorioDeModulos modulos,
    IUsuarioAtual usuarioAtual)
{
    public async Task<IReadOnlyList<ModuloResposta>> ExecutarAsync(CancellationToken cancelamento = default)
    {
        var usuarioId = usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");

        var catalogo = await modulos.ListarParaUsuarioAsync(usuarioId, cancelamento);

        return [.. catalogo.Select(ModuloResposta.De)];
    }
}

/// <summary>
/// <c>PUT /api/v1/core/modulos/{codigo}</c> — liga e desliga um módulo para o usuário.
/// </summary>
/// <remarks>
/// Desativar não apaga dado nenhum: o vínculo fica com <c>Ativo = false</c> e as tabelas do
/// módulo continuam intactas. Reativar devolve tudo como estava.
/// </remarks>
public sealed class AlternarModuloDoUsuario(
    IRepositorioDeModulos modulos,
    IUnidadeDeTrabalhoCore unidadeDeTrabalho,
    IUsuarioAtual usuarioAtual,
    IRelogio relogio)
{
    public async Task<ModuloResposta> ExecutarAsync(
        string codigo,
        bool ativo,
        CancellationToken cancelamento = default)
    {
        var usuarioId = usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");

        var item = await modulos.ObterPorCodigoParaUsuarioAsync(codigo, usuarioId, cancelamento)
            ?? throw ExcecaoDeRecursoNaoEncontrado.De("Módulo");

        ExcecaoDeDominio.Exigir(
            !ativo || item.Modulo is { Ativo: true, DisponivelParaUsuarios: true },
            "Este módulo não está disponível para ativação.");

        var agora = relogio.Agora;
        var vinculo = item.Vinculo;

        if (vinculo is null)
        {
            vinculo = UsuarioModulo.Ativar(usuarioId, item.Modulo.Id, agora);
            modulos.AdicionarVinculo(vinculo);

            if (!ativo)
            {
                vinculo.Desativar(agora);
            }
        }
        else if (ativo)
        {
            vinculo.Reativar(agora);
        }
        else
        {
            vinculo.Desativar(agora);
        }

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return ModuloResposta.De(new ModuloDoUsuario(item.Modulo, vinculo));
    }
}
