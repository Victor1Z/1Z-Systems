using Microsoft.AspNetCore.Mvc;
using OneZ.Api.Models.Comum;
using OneZ.Api.Models.Modulos;
using OneZ.Core.Application.CasosDeUso.Modulos;
using OneZ.Core.Application.CasosDeUso.Permissoes;
using OneZ.Core.Application.Contratos;

namespace OneZ.Api.Controllers;

/// <summary>
/// Ativação de módulos por usuário (princípio arquitetural nº 10). É esta listagem que monta o
/// menu lateral e decide quais rotas o frontend registra.
/// </summary>
[Route("api/v1/core/modulos")]
public sealed class ModulosController : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<IReadOnlyList<ModuloResposta>>>> Listar(
        [FromServices] ListarModulosDoUsuario listar,
        CancellationToken cancelamento) =>
        Envelopar(await listar.ExecutarAsync(cancelamento));

    /// <summary>
    /// Liga e desliga o módulo. A chave é o <c>codigo</c> (<c>finance</c>), e não o Guid: é o
    /// identificador estável que o frontend conhece, e o mesmo que aparece na URL das rotas.
    /// </summary>
    [HttpPut("{codigo}")]
    public async Task<ActionResult<Envelope<ModuloResposta>>> Alternar(
        string codigo,
        [FromBody] AlternarModuloRequisicao requisicao,
        [FromServices] AlternarModuloDoUsuario alternar,
        CancellationToken cancelamento) =>
        Envelopar(await alternar.ExecutarAsync(codigo, requisicao.Ativo!.Value, cancelamento));
}

/// <summary>
/// Permissões do usuário no padrão <c>&lt;modulo&gt;.&lt;entidade&gt;.&lt;acao&gt;</c>.
/// </summary>
/// <remarks>
/// A lista serve para o frontend esconder botão (ergonomia). Autorizar de verdade é papel de cada
/// endpoint — e é por isso que ela pode ser lida por qualquer usuário autenticado.
/// </remarks>
[Route("api/v1/core/permissoes")]
public sealed class PermissoesController : ControladorDeApi
{
    [HttpGet]
    public async Task<ActionResult<Envelope<IReadOnlyList<string>>>> Listar(
        [FromServices] ListarPermissoesDoUsuario listar,
        CancellationToken cancelamento) =>
        Envelopar(await listar.ExecutarAsync(cancelamento));
}
