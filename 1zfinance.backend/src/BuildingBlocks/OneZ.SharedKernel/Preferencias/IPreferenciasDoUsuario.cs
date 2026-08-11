namespace OneZ.SharedKernel.Preferencias;

/// <summary>
/// Leitura e escrita de <c>core.preferencia_usuario</c> por qualquer módulo.
/// </summary>
/// <remarks>
/// Mesmo mecanismo de <see cref="Tempo.ICalendarioDeFeriados"/>, e pelo mesmo motivo: a tabela
/// mora no núcleo, nenhum módulo acessa tabela de outro (princípio arquitetural nº 1), e o
/// contrato publicado no SharedKernel é o que fecha essa distância — a interface aqui, a
/// implementação no <c>Core.Infra.Data</c>, e o módulo dependendo só da interface.
///
/// O primeiro consumidor é o 1Z Carteira, que guarda aqui a carteira selecionada pelo usuário
/// (C-06): é preferência de quem usa, não estado da carteira, e precisa acompanhar a pessoa
/// entre máquinas — o que <c>localStorage</c> não faz.
///
/// A chave segue a convenção da entidade: <c>&lt;modulo&gt;.&lt;chave&gt;</c>.
/// </remarks>
public interface IPreferenciasDoUsuario
{
    /// <summary>Valor da chave para o usuário autenticado, ou nulo se nunca foi definida.</summary>
    Task<string?> ObterAsync(string chave, CancellationToken cancelamento = default);

    /// <summary>
    /// Grava a chave, criando ou sobrescrevendo. <b>Persiste imediatamente</b> — não participa da
    /// unidade de trabalho de quem chama, porque o <c>DbContext</c> é outro.
    /// </summary>
    Task DefinirAsync(string chave, string? valor, CancellationToken cancelamento = default);
}
