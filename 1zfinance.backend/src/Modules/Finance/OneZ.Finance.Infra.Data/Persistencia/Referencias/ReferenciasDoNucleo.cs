namespace OneZ.Finance.Infra.Data.Persistencia.Referencias;

/// <summary>
/// Sombras de <c>core.usuario</c> e <c>core.arquivo</c> dentro do modelo do Finance.
/// </summary>
/// <remarks>
/// Existem para resolver uma tensão real entre duas regras do projeto:
///
/// <list type="number">
///   <item>[[08 - Checklist de Modelagem do Banco]] pede FK de verdade
///   (<c>usuario_id uuid NOT NULL REFERENCES core.usuario(id)</c>) — integridade referencial
///   não deve depender de o código lembrar de validar.</item>
///   <item>O princípio arquitetural nº 1 proíbe um módulo de acessar as tabelas de outro — o
///   domínio do Finance não referencia o assembly do Core.</item>
/// </list>
///
/// A solução: estes tipos ficam <b>só na camada de persistência</b>, são mapeados com
/// <c>ExcludeFromMigrations()</c> (a migration do Finance não cria nem derruba as tabelas do
/// núcleo) e não têm navegação a partir das entidades de domínio. O banco ganha a FK; o domínio
/// continua conhecendo apenas um <c>Guid</c>.
///
/// Consequência operacional: <b>as migrations do Core rodam antes das do Finance</b>. Se um dia o
/// Finance for para um banco próprio, basta remover estes dois tipos.
/// </remarks>
internal sealed class UsuarioExterno
{
    public Guid Id { get; private set; }
}

/// <inheritdoc cref="UsuarioExterno"/>
internal sealed class ArquivoExterno
{
    public Guid Id { get; private set; }
}
