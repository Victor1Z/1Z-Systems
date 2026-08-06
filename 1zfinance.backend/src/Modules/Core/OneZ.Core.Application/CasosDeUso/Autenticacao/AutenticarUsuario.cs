using OneZ.Core.Application.Abstracoes;
using OneZ.Core.Application.Contratos;
using OneZ.Core.Domain.Repositorios;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Core.Application.CasosDeUso.Autenticacao;

/// <summary>
/// <c>POST /api/v1/core/sessao</c> — login.
/// </summary>
public sealed class AutenticarUsuario(
    IRepositorioDeUsuarios usuarios,
    IHashDeSenha hashDeSenha,
    AbridorDeSessao abridorDeSessao,
    IUnidadeDeTrabalhoCore unidadeDeTrabalho)
{
    public async Task<ResultadoDeSessao> ExecutarAsync(
        Credenciais credenciais,
        OrigemDaRequisicao origem,
        CancellationToken cancelamento = default)
    {
        var email = credenciais.Email.Trim().ToLowerInvariant();
        var usuario = await usuarios.ObterPorEmailAsync(email, cancelamento);

        var senhaConfere = usuario is null
            ? ConsumirTempoDeDerivacao(credenciais.Senha)
            : hashDeSenha.Conferir(credenciais.Senha, usuario.SenhaHash);

        // Uma única mensagem para "e-mail inexistente" e "senha errada": distinguir os dois
        // transforma a tela de login em verificador de cadastro.
        if (usuario is null || !senhaConfere)
        {
            throw new ExcecaoDeCredenciaisInvalidas();
        }

        ExcecaoDeDominio.Exigir(
            usuario.PodeAutenticar,
            "Esta conta não está ativa. Fale com o suporte para reativá-la.");

        var sessao = abridorDeSessao.Abrir(usuario, origem);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return sessao;
    }

    /// <summary>
    /// E-mail inexistente também paga o custo da derivação. Sem isto o tempo de resposta
    /// diria ao atacante quais e-mails estão cadastrados: "não existe" volta na hora,
    /// "senha errada" só depois do PBKDF2.
    /// </summary>
    private bool ConsumirTempoDeDerivacao(string senha)
    {
        _ = hashDeSenha.Gerar(senha);
        return false;
    }
}

/// <summary>
/// Credenciais inválidas. A API traduz para 401 — e o cliente HTTP do frontend marca a rota
/// de login com <c>_ignorarRenovacao</c> justamente para não confundir isto com sessão expirada.
/// </summary>
public sealed class ExcecaoDeCredenciaisInvalidas()
    : Exception("E-mail ou senha inválidos.");
