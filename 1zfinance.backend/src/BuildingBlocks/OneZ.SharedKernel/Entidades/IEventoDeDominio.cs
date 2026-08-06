namespace OneZ.SharedKernel.Entidades;

/// <summary>
/// Marcador dos eventos internos da plataforma (<c>TransacaoFinanceiraPaga</c>,
/// <c>ContaProximaDoVencimento</c>, …). O módulo que publica não conhece quem consome.
/// </summary>
public interface IEventoDeDominio
{
    DateTimeOffset OcorridoEm { get; }
}
