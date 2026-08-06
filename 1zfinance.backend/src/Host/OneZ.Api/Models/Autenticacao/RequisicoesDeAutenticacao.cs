using System.ComponentModel.DataAnnotations;
using OneZ.Core.Application.Contratos;

namespace OneZ.Api.Models.Autenticacao;

/// <summary>
/// Modelos de request de autenticação. Espelham os payloads de <c>src/core/auth/auth-api.ts</c>.
/// </summary>
/// <remarks>
/// <b>Por que existem, se a Application já tem contratos de entrada:</b> aqui fica a validação de
/// <i>forma</i> (obrigatório, tamanho, formato de e-mail), que o <c>[ApiController]</c> transforma
/// em 400 com o dicionário <c>errors</c> — exatamente o que <c>aplicarErrosNoFormulario</c> lê para
/// pôr a mensagem embaixo do campo certo. A Application recebe dados já bem-formados e cuida das
/// regras de negócio.
///
/// As mensagens estão em português porque vão direto para a tela.
/// </remarks>
public sealed record CadastroRequisicao
{
    [Required(ErrorMessage = "Informe seu nome.")]
    [StringLength(160, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 160 caracteres.")]
    public string Nome { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe seu e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [StringLength(255)]
    public string Email { get; init; } = string.Empty;

    /// <summary>
    /// Oito caracteres é o mínimo do <c>esquemaCadastro</c> do frontend. Repetir a regra aqui não
    /// é redundância: validação de cliente é conveniência, e o backend é a autoridade.
    /// </summary>
    [Required(ErrorMessage = "Informe uma senha.")]
    [StringLength(200, MinimumLength = 8, ErrorMessage = "A senha deve ter ao menos 8 caracteres.")]
    public string Senha { get; init; } = string.Empty;

    public DadosDeCadastro ParaContrato() => new(Nome, Email, Senha);
}

public sealed record LoginRequisicao
{
    [Required(ErrorMessage = "Informe seu e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe sua senha.")]
    public string Senha { get; init; } = string.Empty;

    public Credenciais ParaContrato() => new(Email, Senha);
}

public sealed record RecuperacaoDeSenhaRequisicao
{
    [Required(ErrorMessage = "Informe seu e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; init; } = string.Empty;
}
