using Microsoft.Extensions.Logging;
using OneZ.Core.Application.Abstracoes;
using OneZ.Core.Application.Contratos;
using OneZ.Core.Domain.Entidades;
using OneZ.Core.Domain.Repositorios;
using OneZ.SharedKernel.Excecoes;
using OneZ.SharedKernel.Modulos;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Core.Application.CasosDeUso.Autenticacao;

/// <summary>
/// <c>POST /api/v1/core/usuarios</c> — cria a conta e já devolve sessão autenticada, que é o
/// que o <c>ProvedorAutenticacao</c> do frontend espera do cadastro.
/// </summary>
public sealed class CadastrarUsuario(
    IRepositorioDeUsuarios usuarios,
    IRepositorioDeModulos modulos,
    IEnumerable<IModuloDaPlataforma> modulosDaPlataforma,
    IHashDeSenha hashDeSenha,
    AbridorDeSessao abridorDeSessao,
    IUnidadeDeTrabalhoCore unidadeDeTrabalho,
    IRelogio relogio,
    ILogger<CadastrarUsuario> log)
{
    public async Task<ResultadoDeSessao> ExecutarAsync(
        DadosDeCadastro dados,
        OrigemDaRequisicao origem,
        CancellationToken cancelamento = default)
    {
        var email = dados.Email.Trim().ToLowerInvariant();

        if (await usuarios.ExisteComEmailAsync(email, cancelamento))
        {
            // 422 com o erro no campo `email` — o formulário de cadastro põe a mensagem
            // embaixo do campo, em vez de um aviso genérico no topo.
            throw new ExcecaoDeValidacao("email", "Este e-mail já está cadastrado.");
        }

        var agora = relogio.Agora;

        var usuario = Usuario.Criar(
            dados.Nome,
            email,
            hashDeSenha.Gerar(dados.Senha),
            fusoHorario: "America/Sao_Paulo",
            agora);

        // Sem serviço de e-mail no MVP, exigir confirmação deixaria todo cadastro sem poder
        // autenticar (PodeAutenticar exige Ativo). A conta nasce confirmada; quando o envio de
        // e-mail entrar, esta linha sai e o fluxo de confirmação toma o lugar dela.
        usuario.ConfirmarEmail(agora);

        usuarios.Adicionar(usuario);

        await AtivarModulosDisponiveisAsync(usuario.Id, agora, cancelamento);

        var sessao = abridorDeSessao.Abrir(usuario, origem);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        // Só depois do commit do núcleo: os dados iniciais de cada módulo têm FK para
        // core.usuario e vivem em outro DbContext, portanto em outra transação.
        await PrepararModulosAsync(usuario.Id, cancelamento);

        return sessao;
    }

    /// <summary>
    /// Todo módulo publicado e liberado ao público entra ativo para o novo usuário. A tela de
    /// configurações permite desativar depois (princípio arquitetural nº 10).
    /// </summary>
    private async Task AtivarModulosDisponiveisAsync(Guid usuarioId, DateTimeOffset agora, CancellationToken cancelamento)
    {
        var catalogo = await modulos.ListarParaUsuarioAsync(usuarioId, cancelamento);

        foreach (var item in catalogo.Where(item => item.Modulo is { Ativo: true, DisponivelParaUsuarios: true }))
        {
            modulos.AdicionarVinculo(UsuarioModulo.Ativar(usuarioId, item.Modulo.Id, agora));
        }
    }

    /// <summary>
    /// Dados iniciais de cada módulo (no Finance: as categorias padrão). Falha aqui não
    /// desfaz o cadastro — a conta existe e é utilizável; a preparação é idempotente e pode
    /// ser repetida. Perder a conta por causa de uma categoria seria o pior dos dois erros.
    /// </summary>
    private async Task PrepararModulosAsync(Guid usuarioId, CancellationToken cancelamento)
    {
        foreach (var modulo in modulosDaPlataforma)
        {
            try
            {
                await modulo.PrepararUsuarioAsync(usuarioId, cancelamento);
            }
            catch (Exception erro)
            {
                log.LogError(
                    erro,
                    "Falha ao preparar o módulo {Modulo} para o usuário {UsuarioId}. A conta foi criada.",
                    modulo.Codigo,
                    usuarioId);
            }
        }
    }
}
