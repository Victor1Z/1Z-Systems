using OneZ.Core.Domain.Entidades;

namespace OneZ.Core.Application.Abstracoes;

/// <summary>
/// Derivação de senha. Interface aqui, implementação no host (<c>OneZ.Api/Autenticacao</c>):
/// escolher PBKDF2, Argon2 ou o hasher do ASP.NET Identity é decisão de infraestrutura, e a
/// camada de aplicação não deve travar nenhuma delas.
/// </summary>
public interface IHashDeSenha
{
    string Gerar(string senha);

    bool Conferir(string senha, string hashArmazenado);
}

/// <param name="Token">JWT de acesso, curto. Vive apenas em memória no cliente.</param>
/// <param name="ExpiraEmSegundos">Validade restante, no formato que o frontend espera em <c>RespostaSessao.expiraEm</c>.</param>
public sealed record TokenDeAcesso(string Token, int ExpiraEmSegundos);

public interface IEmissorDeTokens
{
    TokenDeAcesso EmitirAcesso(Usuario usuario);

    /// <summary>Refresh token opaco de alta entropia. Vai para o cliente em cookie <c>HttpOnly</c>.</summary>
    string GerarRefreshToken();

    /// <summary>
    /// Hash do refresh token, que é o que vai para <c>core.sessao</c>. SHA-256 basta e é o
    /// certo aqui: o token tem 256 bits de entropia, então não há ataque de dicionário a
    /// frear — ao contrário da senha, que exige derivação lenta.
    /// </summary>
    string HashDeRefreshToken(string refreshToken);

    TimeSpan ValidadeDoRefreshToken { get; }
}
