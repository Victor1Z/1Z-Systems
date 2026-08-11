using System.Globalization;
using System.Text;

namespace OneZ.Finance.Domain.Servicos;

/// <summary>
/// Forma canônica usada para comparar <c>MEMO</c> de extrato com padrão de regra.
/// </summary>
/// <remarks>
/// O <c>MEMO</c> não tem padrão fixo entre bancos nem dentro do mesmo banco: acento, caixa e
/// espaço duplo variam de linha para linha ("Compra no débito - Uber  UBER *TRIP"). Comparar o
/// texto cru faria "Alimentação" e "ALIMENTACAO" serem padrões diferentes, e o usuário teria de
/// cadastrar as duas grafias.
///
/// A normalização é aplicada <b>na gravação da regra</b> e <b>na leitura do extrato</b>, sempre
/// pelos dois lados — comparar um lado normalizado com o outro cru não casaria nunca.
/// </remarks>
public static class NormalizadorDeTexto
{
    /// <summary>Maiúsculas, sem acento, sem espaço repetido e sem espaço nas pontas.</summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        // FormD separa a letra do diacrítico; descartar a marca deixa só a letra base.
        var decomposto = texto.Normalize(NormalizationForm.FormD);
        var construtor = new StringBuilder(decomposto.Length);
        var espacoPendente = false;

        foreach (var caractere in decomposto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsWhiteSpace(caractere))
            {
                // Espaço só é emitido quando vier um caractere depois — resolve espaço duplo e
                // espaço nas pontas na mesma passada.
                espacoPendente = construtor.Length > 0;
                continue;
            }

            if (espacoPendente)
            {
                construtor.Append(' ');
                espacoPendente = false;
            }

            construtor.Append(char.ToUpperInvariant(caractere));
        }

        return construtor.ToString().Normalize(NormalizationForm.FormC);
    }
}
