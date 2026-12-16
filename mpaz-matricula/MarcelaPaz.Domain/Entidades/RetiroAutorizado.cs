namespace MarcelaPaz.Domain.Entidades;

/// <summary>
/// Persona autorizada a retirar al estudiante (tabla <c>public.retiro_autorizado</c>).
/// La ficha pide el nombre y el vínculo (por ejemplo, para transportistas o
/// furgones escolares). Los registros anteriores pueden conservar su RUN o IPA
/// en <see cref="Identificador"/>; los nuevos se guardan con ese campo en null.
/// </summary>
public class RetiroAutorizado
{
    public int Id { get; set; }

    public int EstudianteId { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string TipoIdentificador { get; set; } = "RUN";

    public string? Identificador { get; set; }

    public string Vinculo { get; set; } = string.Empty;

    public DateOnly? VigenteDesde { get; set; }

    public DateOnly? VigenteHasta { get; set; }
}
