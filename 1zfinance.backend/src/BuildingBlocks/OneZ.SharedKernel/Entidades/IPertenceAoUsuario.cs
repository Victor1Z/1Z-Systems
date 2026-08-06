namespace OneZ.SharedKernel.Entidades;

/// <summary>
/// Entidade cujo acesso é isolado por usuário. É o gancho do filtro global do EF Core
/// que fecha o risco de IDOR (regra 6 de [[05 - Modelo de Dados]], R-07 da Análise Crítica):
/// nenhuma consulta pode retornar registro de outro usuário, e isso não pode depender
/// de o desenvolvedor lembrar de filtrar em cada query.
/// </summary>
public interface IPertenceAoUsuario
{
    Guid UsuarioId { get; }
}
