namespace OneZ.SharedKernel.Excecoes;

/// <summary>
/// Recurso inexistente <b>ou de outro usuário</b> — os dois casos são a mesma resposta.
/// </summary>
/// <remarks>
/// A indistinção é deliberada (risco R-07, IDOR): o filtro global do EF Core esconde o
/// registro alheio, a consulta volta vazia e a API responde 404. Devolver 403 confirmaria
/// ao atacante que o id existe.
///
/// A camada de API traduz para <c>ProblemDetails</c> 404 com <c>type: resource_not_found</c>,
/// que é o tipo que o frontend já trata em <c>src/core/api/erros.ts</c>.
/// </remarks>
public sealed class ExcecaoDeRecursoNaoEncontrado(string mensagem) : Exception(mensagem)
{
    public static ExcecaoDeRecursoNaoEncontrado De(string recurso) =>
        new($"{recurso} não encontrado(a).");
}
