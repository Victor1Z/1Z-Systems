namespace OneZ.Api.Models.Comum;

/// <summary>
/// Envelope de sucesso da API. Convenção do README raiz: resposta bem-sucedida vai em
/// <c>data</c>; erro vai em <c>ProblemDetails</c>, que já é o formato padrão do ASP.NET Core.
/// </summary>
/// <remarks>
/// O envelope existe para que acrescentar metadados de paginação depois não quebre nenhum
/// consumidor — o payload de negócio nunca esteve na raiz.
/// </remarks>
public sealed record Envelope<T>(T Data)
{
    public static Envelope<T> De(T conteudo) => new(conteudo);
}
