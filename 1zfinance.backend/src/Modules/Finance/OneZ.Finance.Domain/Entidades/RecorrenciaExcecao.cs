using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.recorrencia_excecao</c> — altera ou pula <b>uma ocorrência</b> sem quebrar a série.
/// É o que sustenta a opção "alterar somente esta ocorrência" do escopo de edição.
/// </summary>
/// <remarks>
/// <see cref="DataOriginal"/> é a data que a regra teria produzido; é por ela que o job de
/// geração encontra a exceção antes de criar a transação.
/// </remarks>
public class RecorrenciaExcecao : EntidadeBase
{
    private RecorrenciaExcecao() { }

    public Guid RecorrenciaId { get; private set; }

    public Recorrencia Recorrencia { get; private set; } = null!;

    /// <summary>Data que a regra geraria — chave de busca do job.</summary>
    public DateOnly DataOriginal { get; private set; }

    /// <summary>Data substituta, quando o tipo é <see cref="TipoExcecaoRecorrencia.DataAlterada"/>.</summary>
    public DateOnly? DataAlterada { get; private set; }

    /// <summary>Valor substituto, quando o tipo é <see cref="TipoExcecaoRecorrencia.ValorAlterado"/>.</summary>
    public decimal? ValorAlterado { get; private set; }

    public TipoExcecaoRecorrencia TipoExcecao { get; private set; }

    public string? Observacao { get; private set; }

    public static RecorrenciaExcecao PularOcorrencia(Guid recorrenciaId, DateOnly dataOriginal, string? observacao = null) => new()
    {
        RecorrenciaId = recorrenciaId,
        DataOriginal = dataOriginal,
        TipoExcecao = TipoExcecaoRecorrencia.Pulada,
        Observacao = observacao,
    };

    public static RecorrenciaExcecao AlterarValor(
        Guid recorrenciaId,
        DateOnly dataOriginal,
        decimal valorAlterado,
        string? observacao = null)
    {
        ExcecaoDeDominio.Exigir(valorAlterado >= 0, "O valor alterado não pode ser negativo.");

        return new RecorrenciaExcecao
        {
            RecorrenciaId = recorrenciaId,
            DataOriginal = dataOriginal,
            ValorAlterado = valorAlterado,
            TipoExcecao = TipoExcecaoRecorrencia.ValorAlterado,
            Observacao = observacao,
        };
    }

    public static RecorrenciaExcecao AlterarData(
        Guid recorrenciaId,
        DateOnly dataOriginal,
        DateOnly dataAlterada,
        string? observacao = null) => new()
        {
            RecorrenciaId = recorrenciaId,
            DataOriginal = dataOriginal,
            DataAlterada = dataAlterada,
            TipoExcecao = TipoExcecaoRecorrencia.DataAlterada,
            Observacao = observacao,
        };
}
