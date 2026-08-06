namespace OneZ.Core.Domain.Enums;

/// <summary>
/// Espelha <c>StatusUsuario</c> de <c>src/core/auth/tipos.ts</c> no frontend.
/// </summary>
public enum StatusUsuario
{
    /// <summary>Cadastro criado, e-mail ainda não confirmado. Não autentica.</summary>
    PendenteConfirmacao,
    Ativo,
    /// <summary>Desativado pelo próprio usuário. Reversível.</summary>
    Inativo,
    /// <summary>Bloqueado pela plataforma (tentativas de login, fraude). Não reversível pelo usuário.</summary>
    Bloqueado,
}
