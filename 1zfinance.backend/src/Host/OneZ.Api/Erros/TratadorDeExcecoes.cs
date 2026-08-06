using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Npgsql;
using OneZ.Core.Application.CasosDeUso.Autenticacao;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Api.Erros;

/// <summary>
/// Traduz exceção de domínio em <c>ProblemDetails</c>. É a contraparte de
/// <c>normalizarErro</c> em <c>src/core/api/erros.ts</c>: cada <c>type</c> daqui é um caso que
/// o frontend já sabe tratar.
/// </summary>
/// <remarks>
/// Os <c>type</c> são slugs estáveis (<c>resource_not_found</c>, <c>validation_error</c>) e não
/// URIs: é por eles que o cliente decide entre mostrar erro de campo, derrubar a sessão ou exibir
/// um aviso genérico. Trocá-los é quebra de contrato.
///
/// O que não estiver mapeado aqui <b>não</b> é convertido: sobe como 500 pelo tratamento padrão,
/// que registra o log e não vaza stack trace. Bug de programação não deve ganhar mensagem
/// amigável — ela esconderia o bug.
/// </remarks>
public sealed class TratadorDeExcecoes(
    IProblemDetailsService servicoDeProblemDetails,
    ILogger<TratadorDeExcecoes> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext contexto,
        Exception excecao,
        CancellationToken cancelamento)
    {
        var problema = Traduzir(excecao);

        if (problema is null)
        {
            return false;
        }

        contexto.Response.StatusCode = problema.Status ?? StatusCodes.Status500InternalServerError;

        // Regra de negócio violada é fluxo esperado, não incidente: fica em Information para não
        // afogar o log de erro real.
        log.LogInformation(
            "{Metodo} {Caminho} respondeu {Status} ({Tipo}): {Titulo}",
            contexto.Request.Method,
            contexto.Request.Path,
            problema.Status,
            problema.Type,
            problema.Title);

        return await servicoDeProblemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            Exception = excecao,
            ProblemDetails = problema,
        });
    }

    private static ProblemDetails? Traduzir(Exception excecao) => excecao switch
    {
        ExcecaoDeValidacao validacao => Validacao(validacao),

        // 404 também para recurso de outro usuário — o filtro global devolve "não encontrado", e
        // responder 403 confirmaria ao atacante que o id existe (risco R-07).
        ExcecaoDeRecursoNaoEncontrado naoEncontrado =>
            Montar(StatusCodes.Status404NotFound, "resource_not_found", naoEncontrado.Message),

        ExcecaoDeCredenciaisInvalidas credenciais =>
            Montar(StatusCodes.Status401Unauthorized, "invalid_credentials", credenciais.Message),

        // O frontend usa este 401 para cair na tela de login; a rota de login manda
        // `_ignorarRenovacao` para não confundir senha errada com sessão expirada.
        ExcecaoDeSessaoInvalida sessao =>
            Montar(StatusCodes.Status401Unauthorized, "unauthorized", sessao.Message),

        ExcecaoDeDominio dominio =>
            Montar(StatusCodes.Status400BadRequest, "domain_error", dominio.Message),

        _ => TraduzirBanco(excecao),
    };

    /// <summary>
    /// Violação de constraint que escapou da validação de aplicação. Vira 409 com mensagem
    /// própria, e não 500: o índice único e o <c>CHECK</c> são a última linha de defesa —
    /// principalmente na corrida de duas gerações simultâneas de recorrência, que
    /// <c>ux_recorrencia_ocorrencia</c> resolve.
    /// </summary>
    private static ProblemDetails? TraduzirBanco(Exception excecao)
    {
        if (excecao is not Microsoft.EntityFrameworkCore.DbUpdateException { InnerException: PostgresException postgres })
        {
            return null;
        }

        return postgres.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => Montar(
                StatusCodes.Status409Conflict,
                "conflict",
                "Este registro já existe."),

            PostgresErrorCodes.CheckViolation => Montar(
                StatusCodes.Status400BadRequest,
                "domain_error",
                "Os dados violam uma regra de integridade do sistema."),

            PostgresErrorCodes.ForeignKeyViolation => Montar(
                StatusCodes.Status409Conflict,
                "conflict",
                "Há registros vinculados que impedem esta operação."),

            _ => null,
        };
    }

    private static ProblemDetails Validacao(ExcecaoDeValidacao excecao)
    {
        var problema = new ValidationProblemDetails(
            excecao.ErrosPorCampo.ToDictionary(par => par.Key, par => par.Value))
        {
            Status = StatusCodes.Status422UnprocessableEntity,
            Type = "validation_error",
            Title = excecao.Message,
        };

        return problema;
    }

    private static ProblemDetails Montar(int status, string tipo, string titulo) => new()
    {
        Status = status,
        Type = tipo,
        Title = titulo,
    };
}
