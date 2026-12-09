using MarcelaPaz.Web.Models;

namespace MarcelaPaz.Tests;

/// <summary>
/// Estado y filtro del listado de alumnos: el egresado de 8º básico se
/// distingue de «Sin matrícula», no reemplaza una matrícula del año y el
/// filtro de estado sigue funcionando para los demás estados.
/// </summary>
public class AlumnosListadoTests
{
    private static AlumnoListado Alumno(int id, string? estado = null, bool egresado = false) => new()
    {
        Id = id,
        Nombre = $"Alumno {id}",
        Estado = estado,
        EsEgresado = egresado,
    };

    [Fact]
    public void Egresado_SinMatricula_MuestraEstadoEgresado()
    {
        var alumno = Alumno(1, egresado: true);

        Assert.False(alumno.TieneMatricula);
        Assert.Equal("Egresado", alumno.EstadoTexto);
        Assert.Equal("alumnos__estado--egresado", alumno.EstadoClase);
    }

    [Fact]
    public void SinEgresoNiMatricula_SigueMostrandoSinMatricula()
    {
        var alumno = Alumno(1);

        Assert.Equal("Sin matrícula", alumno.EstadoTexto);
        Assert.Equal("alumnos__estado--sin", alumno.EstadoClase);
    }

    [Fact]
    public void MatriculaDelAnio_MandaSobreElEgreso()
    {
        // El controlador no marca egresado a quien tiene matrícula del año.
        var alumno = Alumno(1, "BORRADOR", egresado: false);

        Assert.Equal("BORRADOR", alumno.EstadoTexto);
        Assert.Equal("alumnos__estado--borrador", alumno.EstadoClase);
    }

    [Fact]
    public void Opciones_AgreganEgresadoDespuesDeLosEstadosDeMatricula()
    {
        var alumnos = new[]
        {
            Alumno(1, "BORRADOR"),
            Alumno(2, egresado: true),
            Alumno(3),
        };

        Assert.Equal(new[] { "BORRADOR", "Egresado", "Sin matrícula" }, EstadosListado.Opciones(alumnos));
    }

    [Fact]
    public void Opciones_SinEgresados_NoOfrecenEseEstado()
    {
        var alumnos = new[] { Alumno(1, "FIRMADA"), Alumno(2) };

        Assert.DoesNotContain("Egresado", EstadosListado.Opciones(alumnos));
        Assert.Contains("Sin matrícula", EstadosListado.Opciones(alumnos));
    }

    [Fact]
    public void Opciones_SiTodosLosSinMatriculaSonEgresados_NoOfrecenSinMatricula()
    {
        var alumnos = new[] { Alumno(1, "FIRMADA"), Alumno(2, egresado: true) };

        var opciones = EstadosListado.Opciones(alumnos);

        Assert.Contains("Egresado", opciones);
        Assert.DoesNotContain("Sin matrícula", opciones);
    }

    [Fact]
    public void FiltrarEgresado_DevuelveSoloEgresados()
    {
        var alumnos = new[]
        {
            Alumno(1, "BORRADOR"),
            Alumno(2, egresado: true),
            Alumno(3, egresado: true),
            Alumno(4),
        };

        var filtrados = EstadosListado.Filtrar(alumnos, "Egresado").ToList();

        Assert.Equal(new[] { 2, 3 }, filtrados.Select(alumno => alumno.Id));
    }

    [Fact]
    public void FiltrarSinMatricula_NoIncluyeEgresados()
    {
        var alumnos = new[]
        {
            Alumno(1, egresado: true),
            Alumno(2),
        };

        var filtrados = EstadosListado.Filtrar(alumnos, "Sin matrícula").ToList();

        Assert.Equal(new[] { 2 }, filtrados.Select(alumno => alumno.Id));
    }

    [Fact]
    public void FiltrarEstadoDeMatricula_SigueFuncionando()
    {
        var alumnos = new[]
        {
            Alumno(1, "FIRMADA"),
            Alumno(2, "BORRADOR"),
            Alumno(3, egresado: true),
        };

        var filtrados = EstadosListado.Filtrar(alumnos, "FIRMADA").ToList();

        Assert.Equal(new[] { 1 }, filtrados.Select(alumno => alumno.Id));
    }

    [Fact]
    public void FiltrarSinEstado_DevuelveTodos()
    {
        var alumnos = new[]
        {
            Alumno(1, "FIRMADA"),
            Alumno(2, egresado: true),
            Alumno(3),
        };

        Assert.Equal(3, EstadosListado.Filtrar(alumnos, null).Count());
        Assert.Equal(3, EstadosListado.Filtrar(alumnos, string.Empty).Count());
    }
}
