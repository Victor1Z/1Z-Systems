using OneZ.Finance.Domain.Enums;

namespace OneZ.Finance.Domain.Extratos;

/// <summary>
/// Contrato de um leitor de arquivo de extrato. <b>Um por formato/banco.</b>
/// </summary>
/// <remarks>
/// É a abstração que o Campo 6 da análise pede desde o início ("suporte a outros bancos sem
/// reescrever o núcleo"). Quem escolhe entre as implementações é o
/// <see cref="RoteadorDeLeitoresDeExtrato"/>, pelo <c>ORG</c>/<c>FID</c> do cabeçalho.
///
/// Um banco novo cujo OFX seja bem-comportado <b>não</b> precisa de implementação nova: o
/// <see cref="LeitorOfxPadrao"/> já o atende. Implementar esta interface só se justifica quando o
/// arquivo de um emissor específico foge do padrão a ponto de a leitura genérica errar.
/// </remarks>
public interface ILeitorDeExtrato
{
    FormatoDeExtrato Formato { get; }

    /// <summary>
    /// Ordem de consulta no roteador: <b>maior primeiro</b>. Leitor específico de banco fica
    /// acima do genérico, que é o último a ser tentado.
    /// </summary>
    int Precedencia { get; }

    /// <summary>Este leitor sabe ler este arquivo? Não deve lançar — arquivo estranho apenas não é reconhecido.</summary>
    bool Reconhece(byte[] conteudo);

    /// <summary>Traduz o arquivo para <see cref="ExtratoLido"/>. Só é chamado depois de <see cref="Reconhece"/> aceitar.</summary>
    ExtratoLido Ler(byte[] conteudo);
}
