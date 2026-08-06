namespace OneZ.SharedKernel.Excecoes;

/// <summary>
/// Violação de regra de negócio. A camada de API traduz para <c>ProblemDetails</c>
/// com status 400/409 — ver [[02 - Stack Tecnológica]] §Padrão de resposta.
/// </summary>
public class ExcecaoDeDominio(string mensagem) : Exception(mensagem)
{
    public static void Exigir(bool condicao, string mensagem)
    {
        if (!condicao)
        {
            throw new ExcecaoDeDominio(mensagem);
        }
    }
}
