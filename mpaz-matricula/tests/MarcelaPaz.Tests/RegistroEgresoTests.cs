using MarcelaPaz.Domain.Entidades;
using MarcelaPaz.Infrastructure.Persistence;
using MarcelaPaz.Web.Models;
using MarcelaPaz.Web.Servicios;
using Microsoft.EntityFrameworkCore;

namespace MarcelaPaz.Tests;

/// <summary>
/// M7: flujo del egreso de 8º básico sobre la base en memoria, con el año 2028
/// de prueba como año activo. Cubre el alta, el duplicado, la corrección, la
/// anulación y la anulación por repetición de 8º.
/// </summary>
public class RegistroEgresoTests
{
    private const int Estudiante = 1;
    private const int Funcionario = 77;

    /// <summary>Año escolar de prueba: posterior a la matrícula de 8º de 2027.</summary>
    private const int AnioActivo = 2028;

    private static readonly DateTimeOffset Ahora = new(2028, 3, 6, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Alta_AlumnoQueTerminoOctavoEn2027_RegistraEgresoDe2027()
    {
        var (db, egresos) = await EscenarioAsync();

        var resultado = await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora);
        await db.SaveChangesAsync();

        Assert.True(resultado.Hecho);
        Assert.Equal((short)2027, resultado.Anio);
        Assert.Contains("año 2027", resultado.Mensaje);

        var egreso = Assert.Single(db.EgresosEstudiante);
        Assert.Equal(Estudiante, egreso.EstudianteId);
        Assert.Equal((short)2027, egreso.Anio);
        Assert.Equal(Funcionario, egreso.RegistradoPor);
        Assert.Equal(Ahora, egreso.RegistradoEn);
        Assert.Null(egreso.AnuladoEn);
        Assert.Null(egreso.AnuladoPor);
    }

    [Fact]
    public async Task Alta_Repetida_NoDuplica()
    {
        var (db, egresos) = await EscenarioAsync();

        await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora);
        await db.SaveChangesAsync();

        var repetido = await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora.AddDays(1));
        await db.SaveChangesAsync();

        Assert.False(repetido.Hecho);
        Assert.Contains("ya estaba registrado", repetido.Mensaje);
        Assert.Contains("año 2027", repetido.Mensaje);
        Assert.Single(db.EgresosEstudiante);
    }

    [Fact]
    public async Task Alta_MatriculaPosteriorAlAnioActivo_Rechaza()
    {
        var (db, egresos) = await EscenarioAsync(anioMatricula: (short)(AnioActivo + 1));

        var resultado = await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora);
        await db.SaveChangesAsync();

        Assert.False(resultado.Hecho);
        Assert.Contains("posterior al año activo", resultado.Mensaje);
        Assert.Empty(db.EgresosEstudiante);
    }

    [Fact]
    public async Task Alta_MismoAnioQueElActivo_RegistraEgresoDelMismoAnio()
    {
        var (db, egresos) = await EscenarioAsync(anioMatricula: (short)AnioActivo);

        var resultado = await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora);
        await db.SaveChangesAsync();

        Assert.True(resultado.Hecho);
        Assert.Equal((short)AnioActivo, resultado.Anio);
        Assert.Single(db.EgresosEstudiante);
    }

    [Fact]
    public async Task Alta_UltimaMatriculaNoEsOctavo_Rechaza()
    {
        var (db, egresos) = await EscenarioAsync(curso: "7° A");

        var resultado = await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora);

        Assert.False(resultado.Hecho);
        Assert.Contains("no es de 8º básico", resultado.Mensaje);
        Assert.Empty(db.EgresosEstudiante);
    }

    [Fact]
    public async Task Correccion_CambiaElAnioYDejaRastro()
    {
        var (db, egresos) = await EscenarioAsync();
        await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora);
        await db.SaveChangesAsync();

        var resultado = await egresos.CorregirAsync(
            Estudiante, 2026, "  El egreso corresponde a 2026  ", AnioActivo, Funcionario, Ahora.AddDays(2));
        await db.SaveChangesAsync();

        Assert.True(resultado.Hecho);
        Assert.Equal((short)2026, resultado.Anio);
        Assert.Contains("corregido a 2026", resultado.Mensaje);

        var egreso = Assert.Single(db.EgresosEstudiante);
        Assert.Equal((short)2026, egreso.Anio);
        Assert.Equal(Funcionario, egreso.CorregidoPor);
        Assert.Equal(Ahora.AddDays(2), egreso.CorregidoEn);
        Assert.Equal("El egreso corresponde a 2026", egreso.MotivoCorreccion);
    }

    [Fact]
    public async Task Correccion_SinMotivoOAnioFuturo_Rechaza()
    {
        var (db, egresos) = await EscenarioAsync();
        await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora);
        await db.SaveChangesAsync();

        var sinMotivo = await egresos.CorregirAsync(Estudiante, 2026, "  ", AnioActivo, Funcionario, Ahora);
        var anioFuturo = await egresos.CorregirAsync(Estudiante, 2029, "Error", AnioActivo, Funcionario, Ahora);

        Assert.False(sinMotivo.Hecho);
        Assert.Contains("motivo", sinMotivo.Mensaje);
        Assert.False(anioFuturo.Hecho);
        Assert.Contains("entre 2000 y 2028", anioFuturo.Mensaje);
        Assert.Equal((short)2027, Assert.Single(db.EgresosEstudiante).Anio);
    }

    [Fact]
    public async Task Anulacion_DejaHistorialYPermiteRegistrarDeNuevo()
    {
        var (db, egresos) = await EscenarioAsync();
        await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora);
        await db.SaveChangesAsync();

        var anulado = await egresos.AnularAsync(Estudiante, "Registro por error", Funcionario, Ahora.AddDays(3));
        await db.SaveChangesAsync();

        Assert.True(anulado.Hecho);
        var historial = Assert.Single(db.EgresosEstudiante);
        Assert.Equal(Ahora.AddDays(3), historial.AnuladoEn);
        Assert.Equal(Funcionario, historial.AnuladoPor);
        Assert.Equal("Registro por error", historial.MotivoAnulacion);

        // Un egreso anulado deja volver a registrarlo.
        var nuevo = await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora.AddDays(4));
        await db.SaveChangesAsync();

        Assert.True(nuevo.Hecho);
        Assert.Equal(2, db.EgresosEstudiante.Count());
        Assert.Single(db.EgresosEstudiante.Where(e => e.AnuladoEn == null));
    }

    [Fact]
    public async Task Anulacion_SinMotivo_Rechaza()
    {
        var (db, egresos) = await EscenarioAsync();
        await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora);
        await db.SaveChangesAsync();

        var resultado = await egresos.AnularAsync(Estudiante, " ", Funcionario, Ahora);

        Assert.False(resultado.Hecho);
        Assert.Contains("motivo", resultado.Mensaje);
        Assert.Null(Assert.Single(db.EgresosEstudiante).AnuladoEn);
    }

    [Fact]
    public async Task RepeticionDeOctavo_AnulaConMotivoFijoYDejaDeContarComoEgresado()
    {
        var (db, egresos) = await EscenarioAsync();
        await egresos.RegistrarAsync(Estudiante, AnioActivo, Funcionario, Ahora);
        await db.SaveChangesAsync();

        var egreso = await egresos.AnularPorRepeticionAsync(Estudiante, Funcionario, Ahora.AddDays(5));
        await db.SaveChangesAsync();

        Assert.NotNull(egreso);
        Assert.Equal(RegistroEgreso.MotivoRepeticion, egreso.MotivoAnulacion);
        Assert.Equal("El estudiante repite 8º básico", egreso.MotivoAnulacion);
        Assert.Equal(Funcionario, egreso.AnuladoPor);
        Assert.Equal(Ahora.AddDays(5), egreso.AnuladoEn);

        // El egreso anulado deja de estar vigente y no aparece en el reporte.
        var filas = db.EgresosEstudiante
            .Select(e => new ReporteEgresados.EgresoConsultado(
                e.EstudianteId, "Alumno de prueba", "12.345.678-9", "8° A", e.Anio,
                e.RegistradoEn, e.AnuladoEn != null))
            .ToList();
        var reporte = ReporteEgresados.Desde(filas, anio: null);

        Assert.Empty(reporte.Anios);
        Assert.Equal(0, reporte.Total);
    }

    [Fact]
    public async Task RepeticionDeOctavo_SinEgreso_NoHaceNada()
    {
        var (db, egresos) = await EscenarioAsync();

        var egreso = await egresos.AnularPorRepeticionAsync(Estudiante, Funcionario, Ahora);
        await db.SaveChangesAsync();

        Assert.Null(egreso);
        Assert.Empty(db.EgresosEstudiante);
    }

    private static async Task<(MatriculaDbContext db, RegistroEgreso egresos)> EscenarioAsync(
        short anioMatricula = 2027,
        string curso = "8° A",
        string estado = "BORRADOR")
    {
        var opciones = new DbContextOptionsBuilder<MatriculaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new MatriculaDbContext(opciones);

        db.Matriculas.Add(new MatriculaAnual
        {
            EstudianteId = Estudiante,
            Anio = anioMatricula,
            Curso = new Curso { Nombre = curso, Activo = true },
            Estado = estado,
        });

        await db.SaveChangesAsync();

        return (db, new RegistroEgreso(db));
    }
}
