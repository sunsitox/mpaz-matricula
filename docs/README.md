# Documentación · Sistema de Matrículas
**Escuela Básica Escritora Marcela Paz**

Índice de la documentación del proyecto. **Primero leer [reunión 1](reunion-01-2026-10-21.md):** son observaciones preliminares del 21-10-2026, pendientes de contrastar con el acta de constitución. El SRS y los mockups previos contienen hipótesis de alcance que no deben tratarse como aprobadas. Los documentos marcados 🏗 son estructuras a completar con el equipo.

## Levantamiento y producto
| Documento | Estado | Contenido |
|---|---|---|
| [reunion-01-2026-10-21.md](reunion-01-2026-10-21.md) | 🏗 Observaciones por validar | Contexto, alcance inicial, propuesta de acceso, riesgos y preguntas para el acta |
| [revision-legal-portal-mpaz.md](revision-legal-portal-mpaz.md) | ✅ Estado revisado 29-11-2026 | Marco legal completo: inventario de datos, Ley 19.628 vigente, Ley 21.719/21.855, Ley 20.584, niñez, PIE, datos del personal, encargados y transferencia internacional; 14 hallazgos y decisiones del sostenedor |
| [SRS_Escuela_Marcela_Paz.md](../../SRS_Escuela_Marcela_Paz.md) | ⚠️ Borrador anterior | Requisitos históricos; revisar diferencias con reunión 1 antes de implementar |
| [systema-matricula-tasks.md](systema-matricula-tasks.md) | ⚠️ Plan anterior | Repriorizar tras el acta |
| [checklist-portal-matricula-modulo-3.md](checklist-portal-matricula-modulo-3.md) | ✅ Estado revisado 06-11-2026 | Avance comprobado, trabajo parcial, pendientes y bloqueos del Módulo 3 |

## Diseño visual
| Documento | Estado | Contenido |
|---|---|---|
| [MOCKUPS.md](MOCKUPS.md) | ✅ Actualizado | v2 (22-10-2026): 5 pantallas en `mockups/figma-svg-v2/` según reunión 1; v1 queda como referencia histórica |
| [design-system.md](design-system.md) | ✅ Completo | Tokens de color, tipografía, componentes y estados visuales |
| [user-flows.md](user-flows.md) | 🏗 Esqueleto revisado | Flujo preliminar para apoderados y personal; validar permisos y pasos con la escuela |

## Requisitos y Arquitectura (futuro)
| Documento | Estado | Contenido esperado |
|---|---|---|
| `requirements.md` | ⬜ Pendiente | Historias de usuario, criterios de aceptación de cada pantalla |
| `api-contract.md` | ⬜ Pendiente | Contratos REST de Estudiantes, Apoderados, Matrículas y Reportes |
| `data-model.md` | ⬜ Pendiente | DER con tablas Estudiantes, Apoderados, EstudianteApoderado, Cursos, Matriculas, AuditoriaLogs |
| `security.md` | ⬜ Pendiente | RBAC, Ley 19.628, políticas de contraseñas |
| [deployment.md](deployment.md) | ✅ Propuesta técnica local | Distribución recomendada, software requerido, PostgreSQL, Cloudflare Tunnel, seguridad, respaldos y secuencia de despliegue; no aplicada al servidor |
| [migracion-servidor-runbook.md](migracion-servidor-runbook.md) | ✅ Preparado localmente | Procedimiento verificable de preflight, instalación, base de datos, release, validación y reversa; no ejecutado en el servidor |
| [plan-mision-egreso-y-bd-local.md](plan-mision-egreso-y-bd-local.md) | 🏗 Plan local, sin ejecutar | Frentes para cerrar el egreso de 8º (constancia, listado, reportes, retención) y pasar la base a PostgreSQL local con Neon de respaldo; decisiones pendientes |
| [politica-retencion-datos.md](politica-retencion-datos.md) | ✅ Aprobada el 09-12-2026 | Reglas R1 a R12 de conservación y borrado; poda manual anual; falta la firma de conocimiento del sostenedor |
| [migracion-base-local-preparacion.md](migracion-base-local-preparacion.md) | ✅ Preparada, sin ejecutar | Inventario de datos, criterios de respaldo, plan de corte, plan de reversa y guion de medición para la base local con Neon de respaldo |
| [respuesta-ti-cloudflare.md](respuesta-ti-cloudflare.md) | ✅ Listo para el colegio | Respuestas a las 8 preguntas de TI y configuración de `matricula.empaz.cl`: Access primero, túnel `mpaz-web`, puerto 5100 y pendientes |

## Guías operativas
| Documento | Estado |
|---|---|
| [LOCATION-GUIDE.md](LOCATION-GUIDE.md) | ✅ Completo — convención de carpetas del repo |
| `../scripts/` | Scripts de setup y automatización |

## Orden de lectura sugerido
1. [Reunión 1](reunion-01-2026-10-21.md) → contexto actualizado, riesgos y decisiones abiertas
2. [Flujos](user-flows.md) → hipótesis de interacción aún por validar
3. [Mockups](MOCKUPS.md) y [sistema de diseño](design-system.md) → antecedentes visuales, no alcance comprometido
4. [Plan inicial](systema-matricula-tasks.md) y [SRS anterior](../../SRS_Escuela_Marcela_Paz.md) → revisar antes de reutilizar
