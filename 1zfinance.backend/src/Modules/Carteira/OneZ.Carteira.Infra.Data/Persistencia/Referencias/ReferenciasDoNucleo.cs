namespace OneZ.Carteira.Infra.Data.Persistencia.Referencias;

/// <summary>
/// Sombra de <c>core.usuario</c> dentro do modelo do 1Z Carteira.
/// </summary>
/// <remarks>
/// Mesmo mecanismo, mesma justificativa e mesma consequência operacional descritas em
/// <c>OneZ.Finance.Infra.Data/Persistencia/Referencias/ReferenciasDoNucleo.cs</c>: o banco ganha
/// a FK de verdade, o domínio continua conhecendo apenas um <c>Guid</c>, e as migrations do Core
/// precisam rodar antes das deste módulo.
///
/// Aqui só existe a sombra de <c>usuario</c>. O módulo não guarda anexo, então
/// <c>core.arquivo</c> não é referenciado.
/// </remarks>
internal sealed class UsuarioExterno
{
    public Guid Id { get; private set; }
}
