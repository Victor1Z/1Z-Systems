namespace OneZ.Api.Models.Diagnostico;

/// <param name="BancoAcessivel">Falso se qualquer módulo não conseguir falar com o Postgres.</param>
/// <param name="Modulos">Estado por módulo, na ordem em que os módulos foram registrados.</param>
public sealed record SaudeResposta(bool BancoAcessivel, IReadOnlyCollection<SaudeDoModulo> Modulos);

public sealed record SaudeDoModulo(string Modulo, bool BancoAcessivel, IReadOnlyCollection<string> MigrationsPendentes);
