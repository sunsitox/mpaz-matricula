namespace MarcelaPaz.Web.Servicios;

/// <summary>
/// Traduce el detalle técnico de un registro de actividad (el JSON que guarda
/// cada acción) a una frase corta para la pantalla Actividad. Así el cambio de
/// rol o el restablecimiento de una contraseña se leen sin abrir la base.
/// </summary>
public static class ActividadResumen
{
    /// <summary>
    /// Devuelve la frase del evento guardado en <paramref name="detalle"/> o
    /// <c>null</c> si el registro no tiene un evento conocido (por ejemplo, una
    /// lectura o una descarga).
    /// </summary>
    public static string? Describir(string? accion, string? detalle)
    {
        var evento = ExtraerEvento(detalle);

        if (evento is null)
        {
            return null;
        }

        return evento switch
        {
            "crear_funcionario" => "Creó una cuenta de funcionario",
            "editar_funcionario" => "Cambió el nombre o los roles de una cuenta",
            "cambiar_estado" => "Activó o desactivó una cuenta",
            "cerrar_rol" => "Cerró un rol de una cuenta",
            "restablecer_contrasena" => "Restableció una contraseña",
            "desbloquear_cuenta" => "Desbloqueó una cuenta",
            "cambio_rol_propio" => "Se agregó o cerró un rol a sí mismo",
            "aviso_direccion_rol_sensible" => "Aviso a Dirección: se agregó un rol con acceso a salud, medicación o datos judiciales",
            "emitir_certificado" => "Emitió un certificado",
            _ => accion == "REEMPLAZAR" ? "Cambió datos de una cuenta" : null,
        };
    }

    /// <summary>Extrae el valor de <c>"evento":"..."</c> sin deserializar el JSON completo.</summary>
    private static string? ExtraerEvento(string? detalle)
    {
        if (string.IsNullOrWhiteSpace(detalle))
        {
            return null;
        }

        const string marca = "\"evento\":\"";

        var inicio = detalle.IndexOf(marca, StringComparison.Ordinal);

        if (inicio < 0)
        {
            return null;
        }

        inicio += marca.Length;

        var fin = detalle.IndexOf('"', inicio);

        return fin <= inicio ? null : detalle[inicio..fin];
    }
}
