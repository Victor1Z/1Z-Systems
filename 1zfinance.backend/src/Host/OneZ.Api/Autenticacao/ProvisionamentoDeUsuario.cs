using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Npgsql;
using OneZ.Core.Application.CasosDeUso.Autenticacao;
using OneZ.SharedKernel.Autenticacao;

namespace OneZ.Api.Autenticacao;

/// <summary>
/// Garante que existe linha em <c>core.usuario</c> para o <c>sub</c> do token antes de qualquer
/// endpoint rodar.
/// </summary>
/// <remarks>
/// <b>Por que middleware e não um caso de uso chamado no login:</b> não existe mais login na API.
/// O usuário se cadastra e se autentica no Keycloak, e a primeira requisição que a aplicação vê
/// pode ser qualquer uma — criar transação, listar contas, abrir o dashboard. Todas elas gravam ou
/// leem com FK para <c>core.usuario</c>. Pendurar o provisionamento numa rota específica deixaria
/// as outras quebrando com violação de chave estrangeira.
///
/// <b>Por que o cache:</b> sem ele seria um <c>SELECT</c> por requisição para responder uma
/// pergunta cuja resposta nunca volta a ser "não" depois da primeira vez. O cache guarda só o
/// <c>sub</c> já provisionado, e a janela existe apenas para não crescer sem limite em um processo
/// de vida longa.
///
/// Roda <b>depois</b> de <c>UseAuthentication</c>: antes disso não há <c>sub</c> nenhum para ler.
/// </remarks>
public sealed class ProvisionamentoDeUsuario(RequestDelegate proximo, IMemoryCache cache)
{
    /// <summary>
    /// Prazo generoso de propósito: reprovisionar por engano não causa dano (a operação é
    /// idempotente), e a chave só sai do cache para liberar memória.
    /// </summary>
    private static readonly TimeSpan Validade = TimeSpan.FromHours(12);

    public async Task InvokeAsync(
        HttpContext contexto,
        IUsuarioAtual usuarioAtual,
        ProvisionarUsuario provisionar,
        ILogger<ProvisionamentoDeUsuario> log)
    {
        var sub = usuarioAtual.Id;

        if (sub is null || cache.TryGetValue(Chave(sub.Value), out _))
        {
            await proximo(contexto);
            return;
        }

        try
        {
            await provisionar.ExecutarAsync(sub.Value, contexto.RequestAborted);
        }
        catch (DbUpdateException erro) when (EhChaveDuplicada(erro))
        {
            // Duas requisições do mesmo usuário novo em paralelo: a segunda perde a corrida na
            // chave primária. A âncora existe, que é tudo o que esta etapa precisava garantir.
            log.LogDebug(erro, "Usuário {Sub} já provisionado por uma requisição concorrente.", sub);
        }

        cache.Set(Chave(sub.Value), true, Validade);

        await proximo(contexto);
    }

    private static string Chave(Guid sub) => $"usuario-provisionado:{sub}";

    private static bool EhChaveDuplicada(DbUpdateException erro) =>
        erro.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
