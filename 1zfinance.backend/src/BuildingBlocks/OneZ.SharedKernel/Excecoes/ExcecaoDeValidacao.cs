namespace OneZ.SharedKernel.Excecoes;

/// <summary>
/// Regra de negócio violada que o usuário pode corrigir <b>num campo específico</b>
/// ("e-mail já cadastrado", "categoria de receita em despesa").
/// </summary>
/// <remarks>
/// Existe separada de <see cref="ExcecaoDeDominio"/> por causa do outro lado do contrato:
/// a API traduz esta em 422 com o dicionário <c>errors</c>, e
/// <c>aplicarErrosNoFormulario</c> (<c>src/core/api/erros.ts</c>) põe a mensagem embaixo do
/// campo certo em vez de num aviso genérico no topo da tela.
///
/// As chaves são os nomes dos campos <b>como o frontend os envia</b> (<c>email</c>,
/// <c>categoriaId</c>) — o normalizador do cliente aceita PascalCase, mas gravar camelCase
/// aqui elimina a tradução.
/// </remarks>
public sealed class ExcecaoDeValidacao : Exception
{
    public ExcecaoDeValidacao(IReadOnlyDictionary<string, string[]> errosPorCampo)
        : base("Os dados informados são inválidos.")
    {
        ErrosPorCampo = errosPorCampo;
    }

    public ExcecaoDeValidacao(string campo, string mensagem)
        : this(new Dictionary<string, string[]> { [campo] = [mensagem] })
    {
    }

    public IReadOnlyDictionary<string, string[]> ErrosPorCampo { get; }
}
