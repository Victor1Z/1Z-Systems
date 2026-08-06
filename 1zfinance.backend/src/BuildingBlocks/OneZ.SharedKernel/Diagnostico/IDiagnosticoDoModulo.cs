namespace OneZ.SharedKernel.Diagnostico;

/// <summary>
/// Estado de infraestrutura de um módulo, respondido em <c>GET /saude</c>.
/// </summary>
/// <remarks>
/// Existe para que a camada de entrada consiga relatar o estado do banco <b>sem referenciar
/// nenhum <c>Infra.Data</c></b>. Quem sabe se o schema está migrado é o módulo; a Api só
/// pergunta. Sem este contrato o <c>Program.cs</c> precisaria injetar os <c>DbContext</c>
/// diretamente — e a regra de dependência da cebola cairia logo no primeiro endpoint.
/// </remarks>
public interface IDiagnosticoDoModulo
{
    /// <summary>Nome do módulo como aparece na resposta: <c>core</c>, <c>finance</c>.</summary>
    string Modulo { get; }

    Task<EstadoDoModulo> ObterEstadoAsync(CancellationToken cancelamento = default);
}

/// <param name="BancoAcessivel">Falso quando o Postgres não responde.</param>
/// <param name="MigrationsPendentes">Vazio quando o schema do módulo está em dia.</param>
public sealed record EstadoDoModulo(bool BancoAcessivel, IReadOnlyCollection<string> MigrationsPendentes);
