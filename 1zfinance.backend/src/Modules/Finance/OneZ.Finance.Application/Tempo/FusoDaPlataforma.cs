namespace OneZ.Finance.Application.Tempo;

/// <summary>
/// Fuso usado para responder "que dia é hoje" nas consultas do módulo.
/// </summary>
/// <remarks>
/// A pergunta importa: <b>D-012</b> separa quatro datas, e "atrasada" é comparação de
/// <c>DateOnly</c>, não de instante — com fuso errado, um vencimento vira atrasado três horas
/// antes ou depois do que deveria.
///
/// O fuso de verdade é <c>core.usuario.FusoHorario</c>, e o Finance não lê tabela do Core
/// (princípio arquitetural nº 1). Enquanto todo usuário nasce em <c>America/Sao_Paulo</c>, fixar
/// o padrão aqui é honesto; quando houver usuário em outro fuso, isto vira um contrato publicado
/// pelo núcleo — e este arquivo é o único lugar a mudar.
/// </remarks>
public static class FusoDaPlataforma
{
    public static readonly TimeZoneInfo Padrao = ResolverPadrao();

    /// <summary>
    /// .NET aceita id IANA no Windows desde a versão 6 (via ICU), mas máquina sem os dados de
    /// fuso completos lançaria na primeira requisição — daí o recuo para UTC em vez de derrubar
    /// a aplicação por causa de um nome de fuso.
    /// </summary>
    private static TimeZoneInfo ResolverPadrao()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
        catch (Exception erro) when (erro is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
