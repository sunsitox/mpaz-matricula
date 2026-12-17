using MarcelaPaz.Domain.Entidades;
using MarcelaPaz.Infrastructure.Persistence;
using MarcelaPaz.Web.Servicios;
using Microsoft.EntityFrameworkCore;

namespace MarcelaPaz.Tests;

/// <summary>
/// Paso 5 · retiro por nombre: una persona nueva se guarda sin RUN y los
/// registros existentes de estudiantes ya confirmados no se modifican.
/// </summary>
public class RetiroPorNombreTests
{
    [Fact]
    public async Task GuardarPaso5_AgregaPersonaPorNombre_SinTocarElRetiroExistente()
    {
        var opciones = new DbContextOptionsBuilder<MatriculaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new MatriculaDbContext(opciones);

        var estudiante = new Estudiante
        {
            TipoIdentificador = "RUN",
            Identificador = "12345678-5",
            Nombres = "Antonia",
            ApellidoPaterno = "Rojas",
            FechaNacimiento = new DateOnly(2015, 3, 10),
        };

        db.Estudiantes.Add(estudiante);
        await db.SaveChangesAsync();

        var existente = new RetiroAutorizado
        {
            EstudianteId = estudiante.Id,
            Nombre = "CAROLINA",
            TipoIdentificador = "RUN",
            Identificador = "11695548-2",
            Vinculo = "ABUELA",
            VigenteDesde = new DateOnly(2026, 12, 1),
        };

        db.RetirosAutorizados.Add(existente);
        await db.SaveChangesAsync();

        var registro = new RegistroFicha(db);
        var datos = new Dictionary<string, string>
        {
            ["tipo identificador"] = "RUN",
            ["cédula de identidad"] = "12.345.678-5",
            ["salida solo al finalizar jornada (SI/NO)"] = "No",
            ["retiro autorizado 01: nombre"] = "CAROLINA",
            ["retiro autorizado 01: vínculo"] = "ABUELA",
            ["retiro autorizado 02: nombre"] = "Juan Pérez (furgón escolar)",
            ["retiro autorizado 02: vínculo"] = "Transportista",
        };

        var resultado = await registro.AplicarTodoAsync(datos, 2027);

        Assert.True(resultado.Guardado);

        var filas = await db.RetirosAutorizados
            .Where(r => r.EstudianteId == estudiante.Id)
            .OrderBy(r => r.Id)
            .ToListAsync();

        Assert.Equal(2, filas.Count);

        var conservado = filas.Single(r => r.Nombre == "CAROLINA");
        Assert.Equal("RUN", conservado.TipoIdentificador);
        Assert.Equal("11695548-2", conservado.Identificador);
        Assert.Equal("ABUELA", conservado.Vinculo);

        var nuevo = filas.Single(r => r.Nombre == "Juan Pérez (furgón escolar)");
        Assert.Equal("OTRO", nuevo.TipoIdentificador);
        Assert.Null(nuevo.Identificador);
        Assert.Equal("Transportista", nuevo.Vinculo);
    }
}
