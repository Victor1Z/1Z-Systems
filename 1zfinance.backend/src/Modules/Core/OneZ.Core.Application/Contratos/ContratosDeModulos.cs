using OneZ.Core.Domain.Repositorios;

namespace OneZ.Core.Application.Contratos;

/// <summary>
/// Espelha <c>ModuloUsuario</c> de <c>src/core/modules/modulos-api.ts</c>. É o que monta o
/// menu dinâmico: módulo com <c>Ativo = false</c> não gera rota nem item de menu no frontend.
/// </summary>
public sealed record ModuloResposta(
    Guid Id,
    string Codigo,
    string Nome,
    string? Descricao,
    string Versao,
    bool Ativo,
    DateTimeOffset? DataAtivacao)
{
    public static ModuloResposta De(ModuloDoUsuario item) => new(
        item.Modulo.Id,
        item.Modulo.Codigo,
        item.Modulo.Nome,
        item.Modulo.Descricao,
        item.Modulo.Versao,
        // Sem vínculo o módulo existe no catálogo mas o usuário nunca o ativou.
        item.Vinculo?.Ativo ?? false,
        item.Vinculo?.Ativo == true ? item.Vinculo.DataAtivacao : null);
}
