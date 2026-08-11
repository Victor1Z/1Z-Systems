using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Extratos;

/// <summary>
/// Leitor de OFX bancário (<c>BANKMSGSRSV1</c> / <c>STMTRS</c>), cobrindo OFX 1.x (SGML) e 2.x (XML).
/// </summary>
/// <remarks>
/// <b>Por que não um parser XML de verdade:</b> OFX 1.x — o que os bancos brasileiros de fato
/// emitem, inclusive o Nubank do arquivo de referência — <b>não é XML</b>. É SGML: as tags folha
/// não fecham (<c>&lt;TRNAMT&gt;-22.90</c> e ponto), e todo <c>XmlReader</c> quebra na primeira
/// delas. Converter SGML para XML antes de ler daria o mesmo trabalho com mais uma etapa onde
/// perder dado. O que este leitor faz é a leitura direta que o formato pede: achar o bloco e
/// pegar o texto entre a tag e o próximo <c>&lt;</c> — regra que vale igual nas duas versões,
/// porque em XML esse "próximo <c>&lt;</c>" é justamente a tag de fechamento.
///
/// Só o extrato de <b>conta</b> é lido. Fatura de cartão (<c>CREDITCARDMSGSRSV1</c>) fica de fora
/// porque cartão é Etapa 3 (D-016) e não há onde lançar as compras ainda.
/// </remarks>
public sealed class LeitorOfxPadrao : ILeitorDeExtrato
{
    /// <summary>Teto de linhas por arquivo. Um mês de conta movimentada fica na casa das dezenas.</summary>
    private const int MaximoDeLinhas = 10_000;

    private static readonly Regex Bloco = new(
        @"<STMTTRN>(?<corpo>.*?)</STMTTRN>",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public FormatoDeExtrato Formato => FormatoDeExtrato.Ofx;

    /// <summary>Genérico: é o último a ser consultado, depois de qualquer leitor específico de banco.</summary>
    public int Precedencia => 0;

    public bool Reconhece(byte[] conteudo)
    {
        var texto = Decodificar(conteudo);

        return texto.Contains("<OFX", StringComparison.OrdinalIgnoreCase)
            && texto.Contains("<STMTTRN", StringComparison.OrdinalIgnoreCase);
    }

    public ExtratoLido Ler(byte[] conteudo)
    {
        var texto = Decodificar(conteudo);

        var linhas = LerLinhas(texto);

        // DTSTART/DTEND são opcionais em alguns emissores; o intervalo real das transações é uma
        // reposta melhor do que um período vazio, e é o que a tela mostra.
        var inicio = Data(texto, "DTSTART")
            ?? linhas.MinBy(linha => linha.DataMovimento)?.DataMovimento
            ?? throw ArquivoInvalido("O extrato não informa período nem transações.");

        var fim = Data(texto, "DTEND")
            ?? linhas.MaxBy(linha => linha.DataMovimento)?.DataMovimento
            ?? inicio;

        return new ExtratoLido(
            FormatoDeExtrato.Ofx,
            Instituicao: Valor(texto, "ORG"),
            IdentificadorDaInstituicao: Valor(texto, "FID"),
            ContaNoBanco: Valor(texto, "ACCTID"),
            Moeda: Valor(texto, "CURDEF"),
            PeriodoInicio: inicio,
            PeriodoFim: fim < inicio ? inicio : fim,
            SaldoInformado: Decimal(texto, "BALAMT"),
            Linhas: linhas);
    }

    private static List<LinhaDeExtrato> LerLinhas(string texto)
    {
        var linhas = new List<LinhaDeExtrato>();
        var vistos = new HashSet<string>(StringComparer.Ordinal);

        foreach (Match bloco in Bloco.Matches(texto))
        {
            if (linhas.Count >= MaximoDeLinhas)
            {
                throw ArquivoInvalido($"O extrato tem mais de {MaximoDeLinhas:N0} transações. Divida o arquivo por período.");
            }

            var corpo = bloco.Groups["corpo"].Value;

            var fitid = Valor(corpo, "FITID");
            var data = Data(corpo, "DTPOSTED");
            var valor = Decimal(corpo, "TRNAMT");

            // Sem FITID não há como deduplicar (Campo 7), e sem data ou valor não há lançamento.
            // Linha assim é defeito do arquivo, não caso de negócio — recusar o arquivo inteiro é
            // mais honesto do que importar um extrato pela metade sem o usuário perceber.
            if (string.IsNullOrWhiteSpace(fitid) || data is null || valor is null)
            {
                throw ArquivoInvalido("Há transação sem FITID, data ou valor no arquivo — o extrato não pode ser importado com segurança.");
            }

            if (valor == 0m)
            {
                continue;
            }

            // FITID repetido dentro do próprio arquivo: mantém a primeira. O índice único do banco
            // rejeitaria a segunda de qualquer forma, e aqui o erro vira algo que o usuário entende.
            if (!vistos.Add(fitid))
            {
                continue;
            }

            linhas.Add(new LinhaDeExtrato(
                fitid,
                data.Value,
                valor.Value,
                TipoOriginal: Valor(corpo, "TRNTYPE"),
                Memo: Valor(corpo, "MEMO") ?? Valor(corpo, "NAME") ?? "Sem descrição"));
        }

        if (linhas.Count == 0)
        {
            throw ArquivoInvalido("Nenhuma transação foi encontrada no arquivo.");
        }

        return linhas;
    }

    /// <summary>
    /// Texto entre <c>&lt;TAG&gt;</c> e o próximo <c>&lt;</c>. Vale para SGML e XML — ver a nota da classe.
    /// </summary>
    private static string? Valor(string texto, string tag)
    {
        var match = Regex.Match(
            texto,
            $@"<{tag}>(?<valor>[^<\r\n]*)",
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            return null;
        }

        var valor = match.Groups["valor"].Value.Trim();

        return valor.Length == 0 ? null : DesescaparEntidades(valor);
    }

    /// <summary>
    /// <c>20260715</c> ou <c>20260715120000[-3:BRT]</c> — só os 8 primeiros dígitos importam.
    /// </summary>
    /// <remarks>
    /// O fuso do carimbo é descartado de propósito. A data de um lançamento é a data que o
    /// extrato mostra ao correntista; convertê-la para outro fuso moveria transações de fim de
    /// noite para o dia seguinte e desalinharia a competência do mês.
    /// </remarks>
    private static DateOnly? Data(string texto, string tag)
    {
        var bruto = Valor(texto, tag);

        if (bruto is null || bruto.Length < 8)
        {
            return null;
        }

        return DateOnly.TryParseExact(
            bruto[..8],
            "yyyyMMdd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var data)
            ? data
            : null;
    }

    /// <summary>Valor monetário do arquivo. Ponto é o separador do OFX; vírgula aparece em emissor desleixado.</summary>
    private static decimal? Decimal(string texto, string tag)
    {
        var bruto = Valor(texto, tag)?.Replace(",", ".", StringComparison.Ordinal);

        return decimal.TryParse(bruto, NumberStyles.Number, CultureInfo.InvariantCulture, out var valor)
            ? valor
            : null;
    }

    /// <summary>
    /// OFX 2.x escapa <c>&amp;</c> e <c>&lt;</c> como XML; OFX 1.x às vezes também. Desfazer é
    /// barato e evita "PADARIA &amp;AMP; CIA" chegando à tela.
    /// </summary>
    private static string DesescaparEntidades(string valor) => valor
        .Replace("&lt;", "<", StringComparison.OrdinalIgnoreCase)
        .Replace("&gt;", ">", StringComparison.OrdinalIgnoreCase)
        .Replace("&quot;", "\"", StringComparison.OrdinalIgnoreCase)
        .Replace("&apos;", "'", StringComparison.OrdinalIgnoreCase)
        // &amp; por último: desfazê-lo antes transformaria "&amp;lt;" em "<".
        .Replace("&amp;", "&", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// UTF-8 quando o arquivo for válido em UTF-8; Latin-1 caso contrário.
    /// </summary>
    /// <remarks>
    /// O cabeçalho declara <c>CHARSET:1252</c>, mas emissor que grava UTF-8 e declara 1252 é
    /// comum o bastante para o declarado não ser confiável. Decodificar por tentativa acerta os
    /// dois casos; confiar no cabeçalho erra num deles — e o sintoma seria acento corrompido no
    /// MEMO, que estraga silenciosamente o casamento das regras.
    /// </remarks>
    private static string Decodificar(byte[] conteudo)
    {
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(conteudo);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(conteudo);
        }
    }

    private static ExcecaoDeValidacao ArquivoInvalido(string mensagem) => new("arquivo", mensagem);
}
