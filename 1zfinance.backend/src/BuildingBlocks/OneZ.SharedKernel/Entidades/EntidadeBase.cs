namespace OneZ.SharedKernel.Entidades;

/// <summary>
/// Raiz de toda entidade persistida da plataforma. Identidade sempre <see cref="Guid"/>
/// gerado no banco (<c>gen_random_uuid()</c>) quando não informado pelo domínio.
/// </summary>
public abstract class EntidadeBase
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();

    private readonly List<IEventoDeDominio> _eventos = [];

    /// <summary>
    /// Eventos internos publicados após o commit — ver [[01 - Arquitetura Modular]]
    /// §Eventos da plataforma. Na v1 são despachados in-process.
    /// </summary>
    public IReadOnlyCollection<IEventoDeDominio> Eventos => _eventos.AsReadOnly();

    protected void RegistrarEvento(IEventoDeDominio evento) => _eventos.Add(evento);

    public void LimparEventos() => _eventos.Clear();

    public override bool Equals(object? obj) =>
        obj is EntidadeBase outra && outra.GetType() == GetType() && outra.Id == Id;

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}
