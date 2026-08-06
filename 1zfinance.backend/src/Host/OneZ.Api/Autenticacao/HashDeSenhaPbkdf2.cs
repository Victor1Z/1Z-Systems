using System.Security.Cryptography;
using OneZ.Core.Application.Abstracoes;

namespace OneZ.Api.Autenticacao;

/// <summary>
/// Derivação de senha com PBKDF2-HMAC-SHA256, sal aleatório por senha e 210 000 iterações.
/// </summary>
/// <remarks>
/// Formato armazenado: <c>pbkdf2-sha256$&lt;iteracoes&gt;$&lt;sal-b64&gt;$&lt;hash-b64&gt;</c>. O
/// número de iterações viaja <b>dentro</b> do hash, então subir o custo depois não invalida as
/// senhas existentes — cada uma continua verificável com o parâmetro com que foi criada.
///
/// A escolha do PBKDF2 é por não trazer dependência: está no <c>System.Security.Cryptography</c>.
/// Argon2id seria preferível e é a troca natural quando um pacote for aceitável — o contrato
/// <see cref="IHashDeSenha"/> existe para que essa troca não passe de um registro no DI.
///
/// A comparação usa <see cref="CryptographicOperations.FixedTimeEquals"/>: comparar bytes com
/// <c>==</c> vaza, pelo tempo de resposta, quantos bytes iniciais do hash estavam certos.
/// </remarks>
public sealed class HashDeSenhaPbkdf2 : IHashDeSenha
{
    private const string Identificador = "pbkdf2-sha256";
    private const int Iteracoes = 210_000;
    private const int TamanhoDoSal = 16;
    private const int TamanhoDoHash = 32;

    public string Gerar(string senha)
    {
        var sal = RandomNumberGenerator.GetBytes(TamanhoDoSal);
        var hash = Derivar(senha, sal, Iteracoes);

        return string.Join('$', Identificador, Iteracoes, Convert.ToBase64String(sal), Convert.ToBase64String(hash));
    }

    public bool Conferir(string senha, string hashArmazenado)
    {
        var partes = hashArmazenado.Split('$');

        if (partes.Length != 4 || partes[0] != Identificador || !int.TryParse(partes[1], out var iteracoes))
        {
            return false;
        }

        try
        {
            var sal = Convert.FromBase64String(partes[2]);
            var esperado = Convert.FromBase64String(partes[3]);

            return CryptographicOperations.FixedTimeEquals(Derivar(senha, sal, iteracoes), esperado);
        }
        catch (FormatException)
        {
            // Hash corrompido no banco não é exceção de infraestrutura: é senha que não confere.
            return false;
        }
    }

    private static byte[] Derivar(string senha, byte[] sal, int iteracoes) =>
        Rfc2898DeriveBytes.Pbkdf2(senha, sal, iteracoes, HashAlgorithmName.SHA256, TamanhoDoHash);
}
