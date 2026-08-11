using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Extratos;

/// <summary>
/// Escolhe o leitor capaz de interpretar o arquivo enviado — o passo "identificar banco pelo
/// <c>ORG</c>/<c>FID</c>" do fluxo do Campo 9.
/// </summary>
/// <remarks>
/// Recebe <b>todos</b> os leitores registrados e pergunta a cada um, do mais específico para o
/// mais genérico, se reconhece o arquivo. Suportar um banco novo passa a ser registrar mais um
/// <see cref="ILeitorDeExtrato"/> no contêiner: nem este roteador, nem o serviço de importação,
/// nem regra financeira nenhuma precisa mudar.
///
/// O roteamento pergunta ao leitor em vez de consultar uma tabela <c>FID → parser</c> de
/// propósito: o critério de reconhecimento pertence a quem sabe ler o formato, e uma tabela
/// central viraria a lista que alguém esquece de atualizar.
/// </remarks>
public sealed class RoteadorDeLeitoresDeExtrato(IEnumerable<ILeitorDeExtrato> leitores)
{
    private readonly IReadOnlyList<ILeitorDeExtrato> _leitores =
        [.. leitores.OrderByDescending(leitor => leitor.Precedencia)];

    /// <summary>
    /// Lê o arquivo com o primeiro leitor que o reconhecer.
    /// </summary>
    /// <exception cref="ExcecaoDeValidacao">
    /// Nenhum leitor reconheceu o formato. É 422 com a mensagem no campo <c>arquivo</c>, e não
    /// 500: mandar o arquivo errado é engano do usuário, não falha do sistema.
    /// </exception>
    public ExtratoLido Ler(byte[] conteudo)
    {
        if (conteudo.Length == 0)
        {
            throw new ExcecaoDeValidacao("arquivo", "O arquivo enviado está vazio.");
        }

        foreach (var leitor in _leitores)
        {
            if (leitor.Reconhece(conteudo))
            {
                return leitor.Ler(conteudo);
            }
        }

        throw new ExcecaoDeValidacao(
            "arquivo",
            "Formato não reconhecido. Envie o extrato em OFX exportado pelo aplicativo do seu banco.");
    }
}
