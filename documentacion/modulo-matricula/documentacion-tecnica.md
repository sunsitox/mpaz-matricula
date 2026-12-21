# Documentación técnica — Portal de Matrícula MPAZ 2027

**Escuela Básica Escritora Marcela Paz** · Versión 2.3 · 21-12-2026

Este documento describe la arquitectura del portal con el modelo **4+1**
(escenarios, lógica, procesos, desarrollo y física) y agrega las vistas que el
colegio y la corrección necesitan para operar el sistema: modelo de datos,
estados, seguridad y despliegue.

Todos los diagramas están escritos en **Mermaid**: el bloque se puede leer en el
Markdown o pegar en [mermaid.live](https://mermaid.live). Las versiones
renderizadas están en `diagramas/` (`.svg` para documentos y `.png` para
presentaciones) y las fuentes sueltas en `diagramas/fuentes/*.mmd`.

> **Datos de alumnos:** los ejemplos y diagramas usan datos ficticios. El
> sistema opera con datos reales de menores y queda cubierto por la Ley 19.628
> (y la Ley 21.719 desde el 15-10-2027).

---

## 1. Resumen del sistema

| Dimensión | Valor |
| --- | --- |
| Tipo | Aplicación web MVC renderizada en servidor (ASP.NET Core 10) |
| Usuarios | Funcionarios del colegio con 9 roles; el apoderado no tiene cuenta |
| Módulos | Matrícula, expediente, documentos, salud/PIE, autorizaciones, medicación TENS, certificados, reportes, alertas, funcionarios, configuración |
| Base de datos | PostgreSQL 16 en el servidor del colegio, base `mpaz`, esquema `mpaz_matricula` con 46 tablas, incluidas las de Identity (`AspNet*`) |
| Documentos | PDF generados en el servidor (QuestPDF) con folio y QR |
| Pruebas | 307 pruebas xUnit y un plan manual con checklist por módulo |
| Despliegue | Servicio systemd detrás de Cloudflare Tunnel; alternativa Docker Compose |

Tres decisiones explican casi todo el diseño:

1. **Una sola base con un esquema por módulo.** El dominio y las cuentas de
   Identity viven en `mpaz_matricula`; la cadena `Auth` existe por si algún
   despliegue separa las cuentas.
2. **Los permisos no están en Identity.** Roles y permisos se resuelven desde
   el DDL (`rol`, `funcionario_rol`, `rol_permiso`) y se traducen a políticas
   `Permiso:AREA:ACCION`.
3. **La auditoría es parte del modelo, no un log.** `registros_acceso` e
   `historial_cambios` son tablas solo-inserción: un `DELETE` es rechazado por
   trigger.

---

## 2. Vista de escenarios (el “+1”)

Responde **para qué existe el sistema y quién lo usa**. El apoderado no inicia
sesión: entrega los datos en la escuela y Secretaría los digita.

<!-- diagrama: 01-escenarios -->
```mermaid
flowchart LR
    subgraph Actores["Actores"]
        direction TB
        SEC["Secretaría"]
        DIR["Dirección"]
        INS["Inspectoría General"]
        UTP["UTP"]
        PIE["Equipo PIE"]
        CON["Convivencia"]
        DOC["Docente"]
        TENS["TENS"]
        ADM["Administración TI"]
        APO["Apoderado (presencial)"]
        PUB["Tercero con un certificado"]
    end

    subgraph Casos["Grupos de casos de uso"]
        direction TB
        G1["Matrícula<br/>crear la ficha en 8 pasos<br/>firmar, confirmar y validar"]
        G2["Expediente<br/>consultar por áreas<br/>cargar y validar documentos<br/>autorizaciones y retiros"]
        G3["Documentos oficiales<br/>emitir certificado<br/>alertas y reportes"]
        G4["Medicación TENS<br/>registrar dosis administrada"]
        G5["Administración<br/>cuentas y roles"]
        G6["Acceso<br/>iniciar sesión<br/>cambiar la clave inicial"]
    end

    SEC --> G1
    SEC --> G2
    SEC --> G3
    SEC --> G6
    DIR --> G1
    DIR --> G3
    DIR --> G6
    INS --> G2
    UTP --> G2
    UTP --> G3
    PIE --> G2
    CON --> G2
    DOC --> G2
    TENS --> G4
    ADM --> G5
    ADM --> G6
    APO -.->|"entrega los datos"| SEC
    PUB --> G3
```

**Lectura del diagrama.** Secretaría concentra el trabajo: crea la ficha, la
formaliza, sube documentos y emite certificados. Dirección valida y firma.
Inspectoría y UTP editan lo suyo (retiros, reportes). PIE, Convivencia y Docente
solo leen. TENS registra dosis. Administración TI administra cuentas y no ve
datos de estudiantes con su propio rol: si necesita revisar un caso, se agrega
temporalmente otro rol y lo cierra al terminar, y el cambio queda en Actividad.
El año escolar lo configuran Secretaría y Dirección, no TI.

**Casos de uso y su documento de origen:**

| Caso | Requisito | Dónde se implementa |
| --- | --- | --- |
| Ficha de 8 pasos | MAT-01, MAT-02, MAT-03 | `FichaController`, `RegistroFicha`, `ValidadorFicha` |
| Firma, confirmación y anulación | MAT-04 | `FichaController`, `RegistroFicha`, `AnulacionMatriculaTests` |
| Corrección con versión nueva | MAT-18 | `ficha_version`, `CorreccionesAuditoriaTests` |
| Documentos y validación | MAT-06, MAT-07, MAT-09, MAT-10 | `ExpedienteDocumentos`, `AlumnosController` |
| Autorizaciones y revocación | MAT-12 | `Autorizaciones`, `AutorizacionesTests` |
| Medicación TENS | MAT-05 | `AlumnosController.RegistrarDosis`, triggers `trg_adm_*` |
| Certificados | — | `CertificadosController`, `CertificadoAlumnoRegularPdf` |
| Alertas automáticas | MAT-17 | `AlertasProgramadas`, vista `v_alertas_vencimiento` |
| Reportes y CSV | MAT-16 | `ReportesController` |

---

## 3. Vista lógica

Responde **cómo está organizado el código**. Cuatro proyectos y una regla: la
capa Web no conoce el proveedor de datos.

<!-- diagrama: 02-logica -->
```mermaid
flowchart TB
    subgraph Web["MarcelaPaz.Web · presentación"]
        direction LR
        MW["Middleware y filtros"] --> CTRL["10 controladores MVC"]
        CTRL --> SERV["Servicios de aplicación"]
        CTRL --> SEG["Seguridad y auditoría"]
        CTRL --> VIEW["Vistas Razor + wwwroot"]
    end

    subgraph Infra["MarcelaPaz.Infrastructure · infraestructura"]
        direction LR
        EF["EF Core + Npgsql"]
        PDF["PDF y QR"]
        IDE["Identity"]
        OID["Emisor SSO"]
        CON["ConexionViva"]
    end

    subgraph Dom["MarcelaPaz.Domain · dominio"]
        direction LR
        ENT["Entidades y enums"]
        IDN["RUN, IPE, IPA"]
        EXC["Reglas y excepciones"]
    end

    PG[("PostgreSQL<br/>esquema mpaz_matricula")]

    Web --> Infra
    Infra --> Dom
    EF --> PG
```

**Responsabilidades por capa:**

| Proyecto | Contiene | No debe contener |
| --- | --- | --- |
| `MarcelaPaz.Web` | Controladores, vistas, servicios de aplicación, seguridad, PDF de presentación | SQL directo ni reglas de persistencia |
| `MarcelaPaz.Domain` | Entidades, enums, identificadores chilenos, validadores puros | Dependencias de EF o ASP.NET |
| `MarcelaPaz.Infrastructure` | DbContext, Identity, OpenIddict, QuestPDF, elección de conexión | Lógica de pantalla |
| `MarcelaPaz.Tests` | 307 pruebas xUnit | Código de producción |

**Controladores y su responsabilidad:**

| Controlador | Rutas principales | Responsabilidad |
| --- | --- | --- |
| `Cuenta` | `/Cuenta/Login`, `/Cuenta/Salida`, `/Cuenta/CambiarContrasena` | Sesión de funcionarios |
| `Home` | `/`, `/Home/EnlacesOficiales` | Panel con indicadores del año y enlaces oficiales |
| `Ficha` | `/Ficha/Buscar`, `/Ficha/Paso1..8`, `/Ficha/Comprobante`, `/Ficha/Version` | Asistente, cierre, corrección, PDF |
| `Alumnos` | `/Alumnos`, `/Alumnos/Detalle`, documentos, retiros, dosis | Expediente por pestañas |
| `Certificados` | `/Certificados`, `/Certificados/Emitir`, `/c/{codigo}` | Emisión y validación pública |
| `Reportes` | `/Reportes/Matriculas`, `/Reportes/Faltantes`, `...Csv` | Reportes y exportación |
| `Alertas` | `/Alertas` | Vencimientos por año |
| `FichasMedicas` | `/personal/fichas-medicas` | Salud del funcionario (UTP/Dirección) |
| `Funcionarios` | `/admin/funcionarios` | Cuentas y roles (ADMIN_TI) |
| `Configuracion` | `/Configuracion/AnioEscolar` | Año escolar activo |
| `Autorizacion` | `/connect/authorize` | Emisor SSO (prototipo) |

La pantalla `/Home/EnlacesOficiales` reúne los cinco enlaces del levantamiento
(certificado de nacimiento, SAE, alumno regular, certificado anual de estudios
e IPE/IPA). Abren en otra pestaña y el portal no guarda contraseñas ni copia
datos. La descarga de un documento del expediente tiene una vista previa
(`ver=true`) para PDF e imágenes: se registra como `LEER`, no como `DESCARGAR`.

---

## 4. Vista de procesos

Responde **qué ocurre en tiempo de ejecución**. Cuatro procesos explican el
sistema; el resto son variantes de estos.

### 4.1 Inicio de sesión y autorización por permiso

<!-- diagrama: 03-proceso-login -->
```mermaid
sequenceDiagram
    autonumber
    actor F as Funcionario
    participant N as Navegador
    participant RL as Rate limiter<br/>(100 POST / 5 min por IP)
    participant C as CuentaController
    participant ID as Identity<br/>(lockout 5 / 15 min)
    participant CP as ClaimsPrincipalFactory
    participant DB as PostgreSQL
    participant MW as Middleware de autorización
    participant VS as VigilanteSesion<br/>(caché 60 s)
    participant AU as registros_acceso

    F->>N: correo y clave
    N->>RL: POST /Cuenta/Login
    RL-->>N: 302 /Cuenta/Login?limite=1 (si se agotó)
    RL->>C: petición permitida
    C->>ID: PasswordSignInAsync
    ID-->>C: fallo (bloqueo a los 5 intentos)
    ID->>CP: usuario válido → construir claims
    CP->>DB: funcionario, roles vigentes, rol_permiso
    DB-->>CP: permisos AREA:ACCION
    CP-->>C: claims + funcionario_id + debe_cambiar_contrasena
    C-->>N: cookie mpaz.matricula (8 h, sin renovación deslizante)
    N->>MW: GET /Alumnos
    MW->>MW: ¿claim permiso GENERAL:LEER?
    MW->>VS: ¿sigue vigente la sesión?
    VS->>DB: activo y permisos actuales (caché 60 s)
    DB-->>VS: permisos de hoy
    alt permiso ausente o rol cerrado
        MW->>AU: DENEGADO con motivo
        MW-->>N: 302 /Cuenta/SinPermiso
    else permiso vigente
        MW-->>N: 200 con la página
    end
```

**Puntos finos:**

- El límite por IP frena la prueba masiva de claves; el bloqueo de Identity es
  por cuenta. Una red escolar completa cuenta como un solo origen.
- La cookie dura 8 horas absolutas y **no** se renueva sola: una sesión
  abandonada muere, no se estira.
- `VigilanteSesion` compara los permisos de la cookie con los de la base en cada
  petición autorizada (memorizado 60 s). Quitar un rol invalida la sesión; un
  permiso nuevo no expulsa a nadie, porque tampoco concede nada hasta el
  próximo ingreso.
- Sin sesión no se audita el rechazo: no hay a quién atribuirlo.

### 4.2 Matrícula de punta a punta

<!-- diagrama: 04-proceso-matricula -->
```mermaid
sequenceDiagram
    autonumber
    actor S as Secretaría
    participant FC as FichaController
    participant RF as RegistroFicha
    participant DB as PostgreSQL
    participant EX as ExpedienteDocumentos
    participant PDF as QuestPDF
    actor D as Dirección

    S->>FC: buscar alumno por RUN o IPE
    FC->>DB: estudiante y matrícula del año activo
    S->>FC: pasos 1 a 8 (POST por paso)
    FC->>FC: ValidadorFicha (RUN/IPE, IPA, obligatorios)
    FC->>RF: guardar borrador
    RF->>DB: matricula_anual (BORRADOR) + datos por área
    S->>FC: confirmar cierre del asistente
    FC->>RF: generar ficha
    RF->>DB: ficha_version VIGENTE + folio MP-2027-00001
    RF->>PDF: snapshot JSONB → PDF
    PDF-->>S: ficha imprimible
    S->>EX: subir escaneo firmado
    EX->>DB: documento + ficha_version.fecha_firma
    S->>RF: confirmar matrícula
    RF->>DB: estado CONFIRMADA con responsable y fecha
    D->>FC: validar (Dirección)
    FC->>DB: validada_por / validada_en
    Note over S,DB: Corregir crea una ficha_version nueva, la anterior queda REEMPLAZADA
```

**Estados y reglas:**

- Solo una matrícula no anulada por estudiante y año (índice único parcial).
- `CONFIRMADA` exige responsable y fecha (restricción en la base).
- Anular exige motivo y libera el año; no borra la fila.
- El PDF se genera desde el `datos_snapshot` congelado: la ficha impresa no
  cambia aunque después se edite el expediente.
- La ficha está pensada para una sola hoja e idealmente se imprime en tamaño
  carta (8,5 × 11 pulgadas) a escala 100 %, sin ajustar a la página.

### 4.3 Certificado de alumno regular

<!-- diagrama: 05-proceso-certificado -->
```mermaid
sequenceDiagram
    autonumber
    actor S as Secretaría
    participant CC as CertificadosController
    participant DB as PostgreSQL
    participant AU as registros_acceso
    actor T as Tercero
    participant PUB as Validación pública

    S->>CC: POST /Certificados/Emitir/{id}
    CC->>CC: ¿DOCUMENTOS:CREAR o EDITAR? (Dirección no emite)
    CC->>DB: matrícula apta del año activo<br/>(FIRMADA, CONFIRMADA o validada)
    CC->>DB: firmante activo con rol DIRECCION
    CC->>CC: código aleatorio + hash SHA-256
    CC->>DB: certificado_emitido con folio CAR-2027-000001
    CC->>AU: EMITIR / DOCUMENTOS / certificado_emitido
    CC-->>S: PDF con QR y URL de validación
    S-->>T: entrega el papel
    T->>PUB: GET /c/{codigo} o folio + código
    PUB->>DB: buscar por hash del código
    alt vigente
        PUB-->>T: folio, iniciales del alumno, curso y vigencia
    else vencido
        PUB-->>T: folio y hasta cuándo valió
    else no existe
        PUB-->>T: sin datos del alumno
    end
```

**Reglas:** el código se guarda solo como hash; el folio es correlativo por año;
la vigencia es de 30 días; un certificado anulado responde inválido. La emisión
se audita con la acción `EMITIR`, agregada al `CHECK` de `registros_acceso` en
el paso 28 (sin esa acción el `INSERT` fallaba y el rastro se perdía).

### 4.4 Registro de dosis administrada (TENS)

<!-- diagrama: 06-proceso-medicacion -->
```mermaid
sequenceDiagram
    autonumber
    actor T as TENS
    participant AC as AlumnosController
    participant CF as Configuración
    participant DB as PostgreSQL
    participant TR as Triggers
    participant AU as registros_acceso

    T->>AC: POST /Alumnos/RegistrarDosis
    AC->>CF: ¿Medicacion:Habilitada?
    alt flag apagado
        AC-->>T: aviso de protocolo TENS pendiente
    else flag encendido
        AC->>DB: prescripción del estudiante
        AC->>TR: INSERT administracion_medicamento
        TR->>TR: rol TENS activo
        TR->>TR: prescripción VIGENTE y validada
        TR->>TR: autorización MEDICACION OTORGADA y vigente
        alt alguna regla falla
            TR-->>AC: excepción con mensaje claro
            AC-->>T: "No se pudo registrar: revise orden y autorización"
        else todo vigente
            TR-->>AC: fila insertada
            AC->>AU: CREAR / MEDICACION
            AC-->>T: "Dosis registrada por TENS"
        end
    end
    Note over DB: administracion_medicamento es solo-inserción:<br/>una corrección es una fila nueva que apunta a la anterior.
```

**Carga de la orden:** el TENS la carga desde la ficha del alumno con
`MEDICACION:CREAR` y Dirección la valida con `MEDICACION:VALIDAR`; hasta esa
validación la dosis queda bloqueada. El caso de asma del mock trae una
prescripción vigente para probar el registro.

---

## 5. Vista de desarrollo

Responde **cómo se organiza el trabajo y qué se puede cambiar sin romper**.

<!-- diagrama: 07-desarrollo -->
```mermaid
flowchart TB
    TST["MarcelaPaz.Tests<br/>307 pruebas xUnit"] -.->|"referencia"| WEB
    WEB["MarcelaPaz.Web<br/>MVC + Razor"] --> INF["MarcelaPaz.Infrastructure<br/>EF Core, Identity, OpenIddict, PDF"]
    INF --> DOM["MarcelaPaz.Domain<br/>entidades, RUN/IPE/IPA, reglas"]
    INF --> PKG["Paquetes: Npgsql, QuestPDF,<br/>QRCoder, OpenIddict, Serilog"]
```

**Dependencias externas (NuGet):**

| Paquete | Versión | Para qué |
| --- | --- | --- |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.3 | Acceso a PostgreSQL |
| `Microsoft.EntityFrameworkCore` | 10.0.16 | Modelo y consultas |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 10.0.16 | Cuentas y hash |
| `Microsoft.Bcl.Cryptography` | 10.0.16 | Criptografía de OpenIddict |
| `OpenIddict.AspNetCore` / `.EntityFrameworkCore` | 7.8.0 | Emisor SSO |
| `QuestPDF` | 2026.9.1 | Fichas y certificados |
| `QRCoder` | 1.8.1 | QR de validación |
| `Serilog.AspNetCore` | 10.0.0 | Registro de la aplicación |
| `xunit` + `Microsoft.NET.Test.Sdk` | 2.9.3 / 17.14.1 | Pruebas |

El 12-12-2026 se subieron los paquetes `Microsoft.*` y
`Microsoft.Bcl.Cryptography` a 10.0.16: esa versión corrige los avisos
GHSA-47j5-f64q-w7xc, GHSA-fq9x-gv3c-8fxr y GHSA-jhxf-6qff-p2jg. El proyecto
queda sin paquetes vulnerables.

**Cómo se prueba.** La suite xUnit cubre reglas de negocio, persistencia en
memoria y documentos. El plan manual `documentacion/proyecto/plan-pruebas-portal-mpaz.xlsx`
(89 casos) cubre lo que exige navegador, permisos por rol y base real. Los
cambios de esquema se agregan como **paso nuevo** en `database/.../pasos/`, no
editando uno ya aplicado, salvo que el paso sea re-ejecutable y lo declare.

---

## 6. Vista física

Responde **dónde corre cada cosa**.

<!-- diagrama: 08-fisica -->
```mermaid
flowchart TB
    subgraph PROD["Producción · matricula.empaz.cl"]
        direction TB
        U["Navegador del funcionario"] --> CF["Cloudflare<br/>DNS + túnel mpaz-web"]
        CF --> APP["Kestrel 127.0.0.1:5101<br/>systemd de usuario: mpaz-matricula.service"]
        APP --> KEYS[("DataProtection<br/>_servidor/privado/keys")]
        APP --> DOCS[("Expediente documental<br/>_servidor/privado/documentos")]
        APP -->|"conexión principal"| PG[("PostgreSQL 16 local<br/>base mpaz · esquema mpaz_matricula")]
        APP -.->|"conexión directa si falla"| PG
        APP --> WS["Web service<br/>de funcionarios"]
        APP --> SSO["Clientes SSO<br/>Asistencia, Notas, web"]
    end

    subgraph LOC["Desarrollo y pruebas"]
        direction TB
        DEV["dotnet run<br/>127.0.0.1:5195"] --> PGL[("PostgreSQL 18<br/>127.0.0.1:5433 · mpaz_matricula")]
        DOCK["Docker Compose<br/>127.0.0.1:5101"] --> PGD[("PostgreSQL 16<br/>contenedor · mpaz_matricula")]
    end
```

**Configuración que producción exige (el arranque falla si falta):**

| Clave | Motivo |
| --- | --- |
| `ConnectionStrings__Default` | Sin base no hay portal; no se usa una conexión implícita |
| `AllowedHosts` | Debe listar el dominio; `*` se rechaza (S-08) |
| `DataProtection__KeysPath` | Conservar cookies entre reinicios y releases |
| `Seguridad__ExigirInicioSesion=true` | El modo revisión solo existe en Development |
| `Seguridad__ForzarCambioContrasenaInicial=true` | La clave inicial compartida no puede sobrevivir |

Además, el arranque **se detiene** si detecta una contraseña de las que
aparecen en el repositorio o en la documentación.

---

## 7. Modelo de datos

46 tablas en `mpaz_matricula`, agrupadas por área. Se muestran en tres
diagramas —el núcleo de la matrícula, las personas y documentos, y la
seguridad— porque uno solo de 46 tablas deja de leerse. La vista completa está
en `documentacion/proyecto/diagrama-relacional.md` (borrador) y en el DDL comentado
(`database/modulos/matricula/pasos/01-ddl-institucional.sql`).

### 7.1 Núcleo: matrícula, ficha, autorizaciones y medicación

<!-- diagrama: 09a-datos-nucleo -->
```mermaid
erDiagram
    ESTUDIANTE ||--o{ MATRICULA_ANUAL : "se matricula"
    CURSO ||--o{ MATRICULA_ANUAL : "recibe"
    MATRICULA_ANUAL ||--o{ FICHA_VERSION : "versiones"
    FICHA_VERSION ||--o{ AUTORIZACION : "se firmo en"
    ESTUDIANTE ||--o{ AUTORIZACION : "otorga"
    PLANTILLA_AUTORIZACION ||--o{ AUTORIZACION : "texto base"
    AUTORIZACION ||--|| PRESCRIPCION : "habilita"
    PRESCRIPCION ||--o{ ADMINISTRACION_MEDICAMENTO : "dosis"

    ESTUDIANTE {
        int id PK
        varchar tipo_identificador "RUN o IPE"
        varchar identificador UK
        varchar nombre_completo
        date fecha_nacimiento
    }
    MATRICULA_ANUAL {
        int id PK
        int estudiante_id FK
        smallint anio
        varchar estado "BORRADOR a ANULADA"
        int curso_id FK
    }
    FICHA_VERSION {
        int id PK
        int matricula_id FK
        smallint numero_version
        varchar folio UK
        varchar estado "VIGENTE o REEMPLAZADA"
        jsonb datos_snapshot
    }
    AUTORIZACION {
        int id PK
        int estudiante_id FK
        varchar tipo "IMAGEN, CONVIVENCIA, MEDICACION"
        varchar estado
        date fecha_firma
    }
    PRESCRIPCION {
        int id PK
        int autorizacion_id FK
        varchar medicamento
        varchar estado "PENDIENTE_VALIDACION a VENCIDA"
        date vigente_hasta
    }
```

### 7.2 Personas, documentos y datos sensibles

<!-- diagrama: 09b-datos-personas -->
```mermaid
erDiagram
    ESTUDIANTE ||--o{ ESTUDIANTE_PERSONA : "vinculo"
    PERSONA ||--o{ ESTUDIANTE_PERSONA : "madre, padre o apoderado"
    ESTUDIANTE ||--o{ CONTACTO_EMERGENCIA : "declara"
    ESTUDIANTE ||--o{ RETIRO_AUTORIZADO : "autoriza"
    ESTUDIANTE ||--o{ DOCUMENTO : "adjunta"
    DOCUMENTO ||--o{ REQUISITO_DOCUMENTAL : "respalda"
    MATRICULA_ANUAL ||--o{ REQUISITO_DOCUMENTAL : "exige"
    ESTUDIANTE ||--o{ ANTECEDENTE_SALUD : "salud"
    ESTUDIANTE ||--o{ SITUACION_MEDICA : "situacion"
    ESTUDIANTE ||--o{ ANTECEDENTE_APOYO : "PIE"
    ESTUDIANTE ||--o{ RESTRICCION_FAMILIAR : "judicial"

    ESTUDIANTE {
        int id PK
        varchar identificador UK
    }
    PERSONA {
        int id PK
        varchar tipo_identificador "RUN o IPA"
        varchar identificador
        varchar nombres
        varchar apellidos
    }
    ESTUDIANTE_PERSONA {
        int estudiante_id PK
        int persona_id PK
        varchar parentesco "MADRE, PADRE, OTRO"
        varchar tipo_apoderado "PRINCIPAL, SECUNDARIO"
        date vigente_desde
    }
    DOCUMENTO {
        int id PK
        int estudiante_id FK
        varchar tipo
        varchar nombre_archivo
        varchar hash
    }
    REQUISITO_DOCUMENTAL {
        int id PK
        int matricula_id FK
        varchar tipo_documento
        varchar estado "PENDIENTE, RECIBIDO, NO_APLICA"
        int documento_id FK
    }
```

### 7.3 Seguridad y auditoría

<!-- diagrama: 09c-datos-seguridad -->
```mermaid
erDiagram
    FUNCIONARIO ||--o{ FUNCIONARIO_ROL : "tiene"
    ROL ||--o{ FUNCIONARIO_ROL : "asigna"
    ROL ||--o{ ROL_PERMISO : "concede"
    FUNCIONARIO ||--o{ REGISTROS_ACCESO : "deja rastro"
    FUNCIONARIO ||--o{ HISTORIAL_CAMBIOS : "modifica"

    FUNCIONARIO {
        int id PK
        varchar correo UK
        varchar nombre
        boolean activo
        varchar sso_sujeto
    }
    ROL {
        int id PK
        varchar codigo UK "9 roles"
        varchar nombre
    }
    ROL_PERMISO {
        int rol_id PK
        varchar area PK "13 areas"
        varchar accion PK "6 acciones"
    }
    REGISTROS_ACCESO {
        bigint id PK
        int funcionario_id FK
        varchar accion "LEER, EXPORTAR, EMITIR..."
        varchar area
        timestamptz ocurrido_en
    }
    HISTORIAL_CAMBIOS {
        bigint id PK
        varchar tabla
        bigint registro_id
        jsonb datos_anteriores
        jsonb datos_nuevos
    }
```

**Reglas estructurales que sostienen la operación:**

- `matricula_anual` tiene un índice único parcial: una sola matrícula no
  anulada por estudiante y año.
- `ficha_version` guarda un `datos_snapshot` JSONB: el PDF impreso no depende de
  tablas que cambian después.
- `autorizacion` exige firmante y fecha para estar `OTORGADA`; `REVOCADA` exige
  fecha de revocación y conserva la firma original.
- `prescripcion` exige `validada_por` y `validada_en` para estar `VIGENTE`.
- `historial_cambios` y `registros_acceso` rechazan `UPDATE` y `DELETE` por
  trigger; solo se poda el resumen técnico de alertas a 12 meses (decisiones 13 y 14).

---

## 8. Estados

Los cuatro ciclos de vida que el sistema hace cumplir. Los tres primeros están
respaldados por `CHECK` en la base; el cuarto, por triggers.

### 8.1 Matrícula anual

<!-- diagrama: 10-estados-matricula -->
```mermaid
stateDiagram-v2
    direction TB
    [*] --> BORRADOR
    BORRADOR --> FICHA_GENERADA : cerrar asistente
    FICHA_GENERADA --> FIRMADA : subir escaneo firmado
    FIRMADA --> CONFIRMADA : confirmar con responsable
    CONFIRMADA --> ANULADA : anular con motivo
    BORRADOR --> ANULADA : anular con motivo
    FICHA_GENERADA --> ANULADA : anular con motivo
    FIRMADA --> ANULADA : anular con motivo
    ANULADA --> [*]
```

### 8.2 Ficha, autorización y prescripción

<!-- diagrama: 10b-estados-documentos -->
```mermaid
flowchart LR
    subgraph PRES["Prescripción"]
        direction LR
        P1["PENDIENTE_VALIDACION"] -->|"validar orden"| P2["VIGENTE"]
        P2 -->|"suspender"| P3["SUSPENDIDA"]
        P2 -->|"pasa la vigencia"| P4["VENCIDA"]
    end

    subgraph AUT["Autorización"]
        direction LR
        A1["PENDIENTE"] -->|"firmar"| A2["OTORGADA"]
        A1 -->|"rechazar"| A3["RECHAZADA"]
        A2 -->|"revocar con motivo"| A4["REVOCADA"]
        A2 -->|"pasa la vigencia"| A5["VENCIDA"]
        A2 -->|"nueva versión"| A6["REEMPLAZADA"]
    end

    subgraph FICHA["Ficha de matrícula"]
        direction LR
        F1["VIGENTE"] -->|"corregir con motivo"| F2["REEMPLAZADA"]
    end
```

**Lo que no se puede hacer:** confirmar sin ficha vigente, validar sin ser
Dirección, emitir certificado con matrícula en borrador o anulada, registrar
dosis sin orden vigente y autorización otorgada, o borrar una fila de auditoría.

---

## 9. Seguridad

Responde **qué defensas se aplican en cada petición**. La seguridad no está en
una capa: está repartida en el pipeline, en el handler de permisos y en la base.

<!-- diagrama: 11-seguridad -->
```mermaid
flowchart TB
    REQ["Petición HTTP"] --> FH["ForwardedHeaders<br/>solo proxy local"]
    FH --> HDR["Cabeceras de seguridad<br/>CSP, X-Frame-Options, nosniff,<br/>Referrer-Policy, Permissions-Policy"]
    HDR --> HTTPS["HTTPS + HSTS<br/>(solo producción)"]
    HTTPS --> STAT["Archivos estáticos"]
    STAT --> RL["Rate limiter de login"]
    RL --> AUTH["Autenticación por cookie"]
    AUTH --> CACHE["no-store en respuestas autenticadas"]
    CACHE --> AUTZ["Autorización por permiso<br/>AREA:ACCION"]
    AUTZ --> CHG["Cambio de clave obligatorio"]
    CHG --> AF["Antiforgery global<br/>todo POST exige token"]
    AF --> CTRL["Controlador"]

    AUTZ -.->|"falta el permiso"| DEN["403 / SinPermiso<br/>+ fila DENEGADO"]
    AUTH -.->|"sin sesión"| LOGIN["302 /Cuenta/Login"]
```

| Defensa | Dónde | Qué evita |
| --- | --- | --- |
| Políticas `Permiso:AREA:ACCION` | `AutorizacionPorPermiso` | Acceso por URL directa a otra área |
| `VigilanteSesion` | Cada petición autorizada (caché 60 s) | Cookie viva de alguien despedido o sin el rol |
| Antiforgery global | `AutoValidateAntiforgeryToken` | POST cruzados desde otro sitio |
| `no-store` | Middleware posterior a la autenticación | Datos de menores en la caché del navegador |
| CSP sin scripts externos | Middleware de cabeceras | Inyección de scripts de terceros |
| Rate limit + lockout | Pipeline + Identity | Fuerza bruta por IP y por cuenta |
| Auditoría de lectura | `registros_acceso` | Falta de trazabilidad de quién vio qué |
| Solo-inserción | Triggers en auditoría | Borrado o alteración del rastro |
| Archivos fuera de `wwwroot` | `ExpedienteDocumentos` | Descarga directa sin permiso |

**Datos personales.** El portal no tiene rutas para apoderados; la única
entrada es el login de funcionarios. Las áreas sensibles (`SALUD`, `PIE`,
`JUDICIAL`, `FAMILIA`) no se consultan si el rol no las tiene: no es que se
oculten en la vista, es que la consulta no se hace.

---

## 10. Protección de datos personales

El portal trata datos de menores —incluidos datos sensibles de salud, PIE y
situación judicial— y datos de salud de funcionarios. Eso lo pone dentro del
ámbito de la **Ley 21.719**, que reemplaza a la Ley 19.628.

### 10.1 Cuándo rige y por qué importa ahora

| Hito | Fecha |
| --- | --- |
| Publicación de la Ley 21.719 | 13-12-2024 |
| Vigencia original (01-12-2026) | Postergada al 15-10-2027 por la Ley 21.855 (publicada el 23-11-2026) |
| **Vigencia actual: 15-10-2027** | Fijada por la **Ley 21.855**, promulgada el 19-11-2026 y publicada el 23-11-2026 |
| Hasta esa fecha | Rige la Ley 19.628 |

La Ley 21.855 cambió la fecha, no las obligaciones: los derechos del titular,
las bases de licitud, los deberes del responsable y el régimen de multas de la
Ley 21.719 quedan igual. Por eso la entrega de este año se documenta ya contra
la ley que va a regir el próximo, y no sólo contra la 19.628.

### 10.2 Qué ya cumple el portal

| Exigencia | Cómo se cumple |
| --- | --- |
| Acceso sólo con cuenta de funcionario | `Seguridad:ExigirInicioSesion=true`; no hay registro público |
| Mínimo necesario por rol y área | Matriz `rol_permiso` (13 áreas × 6 acciones); sin permiso el bloque ni se consulta |
| Trazabilidad de lecturas y cambios | `registros_acceso` e `historial_cambios`, ambos sólo-inserción |
| Datos sensibles separados | Salud, PIE, judicial y medicación son áreas propias; los archivos viven fuera de `wwwroot` |
| Sin cesión a terceros | No hay correo ni analítica de terceros; el web service externo no recibe la contraseña por defecto (`WebService:EnviarContrasena=false`, 3-12-2026) |
| Conservación sin borrado | Expediente y auditoría no se eliminan; sólo se poda el resumen técnico de alertas |
| Documentos reemplazados | Quedan inactivos, no se borran |

### 10.3 Brechas para el 15-10-2027

| # | Qué falta | Quién lo resuelve |
| --- | --- | --- |
| 1 | **Aviso de privacidad** visible: qué datos, para qué, por cuánto tiempo y cómo ejercer los derechos | Sostenedor aprueba; el portal lo publica |
| 2 | **Procedimiento ARSOP** (acceso, rectificación, supresión, oposición, portabilidad) con plazos y canal | Sostenedor define; Secretaría ejecuta |
| 3 | **Tabla de retención por tipo de dato** (fichas de egresados, licencias del personal) | Sostenedor aprueba |
| 4 | **Responsable de datos** designado y con canal de contacto | Sostenedor nombra |
| 5 | **Evaluación de impacto** para salud, PIE y judicial | Responsable de datos |
| 6 | **Encargados de tratamiento**: contrato o acuerdo de tratamiento con Cloudflare y, si se usa una base externa, con su proveedor; registro de actividades | Coordinación + sostenedor |
| 7 | **Notificación de brechas** a la Agencia y a los afectados | Responsable de datos |
| 8 | **Datos de menores**: constancia de la autorización del apoderado en la ficha | Ya existe la firma; falta el texto legal aprobado |

Las siete primeras no son trabajo de código: son decisiones y documentos del
colegio. La octava depende del texto legal de las autorizaciones, que hoy se
guarda como «Pendiente de aprobación (Dirección)» con el nombre de quien
aprueba.

### 10.4 Qué se implementaría en el portal

Cuando el colegio apruebe los puntos 1 a 4, en el portal quedaría:

1. Una página pública de aviso de privacidad (accesible sin sesión), enlazada
   desde el login y desde el pie de las fichas. **Mecanismo ya implementado
   el 3-12-2026** (`PrivacidadController`, ruta `/privacidad`, texto configurable
   en `Privacidad:AvisoHtml`): mientras el sostenedor no apruebe el texto
   definitivo se muestra el pendiente institucional.
2. Un formulario de solicitud ARSOP que registre la petición, el plazo y la
   respuesta, con su fila en `registros_acceso`.
3. La tabla de retención como parámetro de configuración, no como código.
4. El registro de actividades de tratamiento como documento derivado de esta
   misma arquitectura: áreas, finalidades, plazos y encargados.

> Este apartado orienta el diseño; no es asesoría legal. La calificación de
> cada tratamiento la hace el sostenedor con su abogado.

---

## 11. Operación

### 11.1 Camino de un cambio hasta producción

<!-- diagrama: 12-operacion -->
```mermaid
flowchart TB
    DEV["Cambio en el código"] --> BUILD["dotnet build -c Release"]
    BUILD -->     TEST["dotnet test<br/>307 pruebas"]
    TEST -->|"falla"| DEV
    TEST -->|"pasa"| REL["Publicación<br/>_servidor/actualizar.sh"]
    REL --> SVC["systemd de usuario: reiniciar mpaz-matricula"]
    SVC --> SMOKE["Verificación<br/>login, panel, un módulo"]
    SMOKE -->|"error"| ROLL["Volver a la publicación anterior<br/>(symlink _servidor/actual)"]
    SMOKE -->|"ok"| OK["Portal en producción"]
```

### 11.2 Esquema de la base

`aplicar.sh` recorre `database/.../pasos/` en orden numérico y aplica lo que
falta; `--neon` omite los pasos que crean roles. Las instalaciones nuevas usan
los tres archivos de `instalacion/`, que ya incluyen el esquema completo.

| Necesidad | Paso |
| --- | --- |
| Esquema completo en base nueva | `instalacion/01`, `02`, `03` |
| Base existente sin `EMITIR` en auditoría | `28-accion-emitir-en-registros-acceso.sql` |
| Alertas de vencimiento | `12`, `13` |
| Ficha de salud del personal | `25`, `26` |
| Retiro autorizado por nombre | `46-retiro-por-nombre.sql` |

### 11.3 Respaldo y restauración

En el servidor hay dos respaldos diarios en `/srv/mpaz-data/backups/matriculas/`,
con retención de 14 días: `respaldar-archivos.sh` a las 02:00 (documentos y
claves) y `respaldar-base.sh` a las 02:30 (base PostgreSQL 16 local,
`mpaz-base-<fecha>.dump` en formato custom). El script histórico
`respaldar-neon.sh` ya no se ejecuta: el cron usa `respaldar-base.sh`.

El 18-12-2026 se restauró el último respaldo en la base temporal
`mpaz_restore_test`: 232 estudiantes, 231 matrículas y 52 disparadores, sin
errores; después se eliminó la base temporal. También se probó antes en copia
local el 17-11-2026. El expediente documental vive fuera de la base
(`Documentos__RutaBase`) y se respalda por separado: un respaldo de la base sin
esos archivos deja requisitos apuntando a documentos inexistentes. La copia
externa cifrada queda pendiente de conversar con el colegio: si el colegio ya
tiene un mecanismo o no la considera necesaria, no se configura.

---

## 12. Límites conocidos

| Límite | Consecuencia | Estado |
| --- | --- | --- |
| Historial de certificados sin reimprimir ni anular | Si se pierde el PDF hay que emitir otro | Abierto |
| Protocolo TENS | Aprobado el 10-12-2026; la medicación queda habilitada por configuración | Cerrado |
| Matriz de permisos sin cargar en la base del colegio | Tras el login, las pantallas responden 403 | Abierto |
| SSO en prototipo | `/connect/authorize` no está probado con clientes reales | Fuera de alcance de esta etapa |
| Ley 21.719 | Mecanismo de aviso implementado (`/privacidad` configurable); falta el texto definitivo y el procedimiento ARSOP; detalle en la sección 10 | Rige el 15-10-2027 |

---

## 13. Diagramas y cómo regenerarlos

Los quince diagramas están insertados como figuras en `documentacion-tecnica.pdf`
(con índice de figuras al inicio del documento). Esta tabla es el catálogo de
fuentes: el PDF los toma de `diagramas/*.png`.

| Archivo | Qué muestra |
| --- | --- |
| `01-escenarios` | Actores y grupos de casos de uso |
| `02-logica` | Capas, proyectos y componentes |
| `03-proceso-login` | Login, cookie, permiso y sesión revocada |
| `04-proceso-matricula` | Ficha, folio, firma, confirmación y validación |
| `05-proceso-certificado` | Emisión, folio y validación pública |
| `06-proceso-medicacion` | Registro de dosis y triggers |
| `07-desarrollo` | Proyectos, dependencias y esquema |
| `08-fisica` | Producción y ambiente local |
| `09a-datos-nucleo` | Matrícula, ficha, autorización y prescripción |
| `09b-datos-personas` | Personas, documentos y datos sensibles |
| `09c-datos-seguridad` | Roles, permisos y auditoría |
| `10-estados-matricula` | Ciclo de la matrícula anual |
| `10b-estados-documentos` | Ficha, autorización y prescripción |
| `11-seguridad` | Pipeline de defensas |
| `12-operacion` | De un cambio a producción |

Cada uno existe en `diagramas/` como `.svg` (para PDF) y `.png` (para
presentaciones). Los bloques de este documento son la fuente. Para volver a
renderizarlos:

```bash
cd documentacion/modulo-matricula
python extraer_diagramas.py          # escribe diagramas/fuentes/*.mmd

HERR=_herramientas
for f in diagramas/fuentes/*.mmd; do
  n=$(basename "$f" .mmd)
  "$HERR/node_modules/.bin/mmdc" -i "$f" -o "diagramas/$n.svg" \
      -c "$HERR/mermaid-config.json" -b white
  "$HERR/node_modules/.bin/mmdc" -i "$f" -o "diagramas/$n.png" \
      -c "$HERR/mermaid-config.json" -b white --size 1800 -s 2
done
```

`_herramientas/` contiene `mermaid-cli` instalado solo para esta carpeta y no se
versiona. Si no está, se puede instalar de nuevo con
`npm install @mermaid-js/mermaid-cli` dentro de esa carpeta, o pegar cada bloque
en [mermaid.live](https://mermaid.live).

---

## Anexo A. Matriz de permisos

Acceso efectivo del portal al 14-12-2026. Las filas son las áreas de permiso
de `rol_permiso` y las columnas, los nueve roles. La segunda tabla cubre las
secciones que no son un área propia.

**Leyenda:** **L** = leer · **C** = crear · **E** = editar · **V** = validar ·
**X** = exportar · **A** = administrar · **—** = sin acceso. Un asterisco
remite a las notas.

### A.1 Acciones por área y rol

| Área | SEC | DIR | INS | PIE | UTP | CONV | TENS | DOC | TI |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| General | L C E X | L V X | L E | L | L X | L | L | L | — |
| Familia | L C E | L | L E | L | L | L | L | — | — |
| Retiro | L | L | L | — | L C E | L C E | — | — | — |
| Salud | L C E | L C E | — | L | L C E | — | L V | — | — |
| PIE | — | L | —* | L | L | — | — | — | — |
| Judicial | L C E | L | — | — | L | — | — | — | — |
| Autorizaciones | L C E | L V | L | — | L | L | — | — | — |
| Medicación | — | L V | — | — | L | — | L C A | — | — |
| Documentos | L C E X | L V X | L | L | L X | L | L | — | — |
| Situación familiar | — | L | L* | L* | L C E | L C E | — | — | — |
| Auditoría | L | L | L* | — | — | — | — | — | L |
| Administración | — | — | — | — | — | — | — | — | L A |
| Egreso de 8º | L C E X | L C E X | L C E X | — | — | — | — | — | — |

### A.2 Secciones del portal por rol

| Sección | Roles que la ven |
| --- | --- |
| Certificados | SEC, DIR, INS, PIE, UTP, CONV (exige `DOCUMENTOS:LEER`; TENS queda fuera) |
| Alertas de vencimiento | SEC, DIR |
| Enfermería (panel TENS) | TENS, UTP (exige `MEDICACION:LEER`; Dirección queda fuera) |
| Órdenes médicas | TENS, UTP y DIR (exige `MEDICACION:LEER`; solo DIR valida) |
| Actividad y auditoría | SEC, DIR, TI |
| Fichas médicas del personal | DIR, UTP (por nombre de rol) |
| Descarga de la ficha de matrícula | SEC, DIR, INS, UTP, CONV |
| Eliminar alumno (tarjeta al final de General) | SEC, DIR (por nombre de rol; motivo obligatorio y auditoría) |

### A.3 Notas

- **PIE e Inspectoría:** el portal oculta a Inspectoría el apartado de PIE y el
  de salud, aunque la tabla conserve la fila `PIE:LEER`.
- **UTP y PIE:** UTP sí tiene la fila `PIE:LEER` en la base y el portal le
  muestra el apartado. La ocultación por rol afecta solo a Inspectoría.
- **Medicación:** TENS carga la orden médica en `/ordenes-medicas/cargar` y
  Dirección la valida con `MEDICACION:VALIDAR`. Quien cargó la orden no puede
  validarla. El TENS ya no tiene `MEDICACION:VALIDAR`.
- **Situación familiar:** la ven UTP, Convivencia, PIE, Inspectoría y Dirección.
  PIE e Inspectoría la ven por rol, sin fila propia en `rol_permiso`. Solo UTP y
  Convivencia la registran.
- **Auditoría:** la tabla conserva `AUDITORIA:LEER` solo para Inspectoría; el
  portal le oculta la sección Actividad. UTP y Convivencia no tienen esa fila.
- **PDF de la ficha:** se arma solo con las secciones que la sesión puede leer.
  Secretaría no tiene `PIE:LEER`, así que su PDF sale sin el bloque PIE aunque
  el asistente lo pida.
- **Alertas:** TENS, Inspectoría, Convivencia y UTP no ven el apartado, aunque
  tengan el permiso del área.
- **Medicación:** TENS registra dosis solo con `Medicacion:Habilitada=true`,
  orden vigente validada y autorización otorgada.
- **Reglas por rol:** las restricciones con asterisco viven en
  `Seguridad/AccesoSecciones.cs` y se aplican junto con la tabla de permisos.
- **Eliminar alumno:** no es una fila de `rol_permiso`; se autoriza por nombre
  de rol (`SECRETARIA` o `DIRECCION`), exige motivo y queda en auditoría.

El detalle rol por rol está en `documentacion/proyecto/roles-permisos-actuales.md`.

---

## 11. Estado del sistema al 21-12-2026

Esta sección resume el estado comprobado contra el código y contra la base.

### 11.1 Seguridad y cuentas

- **Cambios de cuenta en Actividad.** Crear una cuenta, cambiar nombre o
  roles, cerrar un rol, restablecer la contraseña y desbloquear quedan en
  `registros_acceso`. La pantalla Actividad los muestra con una frase en
  palabras («Restableció una contraseña», «Cerró un rol de una cuenta») en la
  columna Detalle.
- **Auditoría de la configuración.** El paso 44 crea los disparadores de
  auditoría de `rol`, `rol_permiso` y `anio_escolar` con
  `fn_auditar_cambio_config()`, que admite las tablas sin columna `id`. Está
  aplicado en la base del servidor del colegio desde el 17-12-2026, con
  respaldo previo.
- **Validación pública del certificado.** `/c/{código}` y
  `/Certificados/Validar` tienen un límite de 30 consultas cada 5 minutos por
  IP. La página muestra iniciales y curso, no el nombre completo del menor.
- **Vigencia del certificado.** Se calcula como emisión + 30 días
  (`EmisionCertificado.DiasVigencia`); la tabla no guarda una columna de
  vigencia porque no hace falta. El papel y la validación pública dicen la
  misma fecha.
- **Texto legal.** La fecha de la Ley 21.719 (15-10-2027) es correcta: la Ley
  21.855 postergó la vigencia del 01-12-2026.

### 11.2 Estados y validación

- **La base no impide saltos de estado.** Solo limita los valores posibles y
  exige responsable y fecha en `CONFIRMADA`; el orden lo controla la
  aplicación, en `RegistroFicha`.
- **Matrícula «validada».** La fuente de verdad es
  `matricula_anual.validada_en` (con `validada_por`). `ficha_version.estado_validacion`
  describe la revisión de esa versión de la ficha. El certificado se emite con
  matrícula firmada, confirmada o con `validada_en` no nulo.
- **Egreso.** La tarjeta «Egreso de 8º básico» ocupa el ancho completo al
  inicio de la pestaña General de la ficha y su botón abre una sola ventana
  modal con el resumen (año, fecha y responsable), la constancia, la corrección
  del año y la anulación. También se registra desde la renovación: si el alumno
  terminó 8º, la renovación muestra la pantalla de confirmación y esa
  confirmación registra el egreso. Las dos rutas dejan el mismo registro. Se
  permite registrar en el año activo cuando el alumno ya terminó 8º, o en un
  año anterior; solo se bloquea si la matrícula de 8º es posterior al año
  activo.
- **Eliminar alumno.** Desde la tarjeta roja al final de la pestaña General,
  solo Secretaría y Dirección (por nombre de rol), con motivo obligatorio,
  confirmación y registro en auditoría. Es un borrado completo en una sola
  transacción (`EliminarEstudiante`): desactiva y reactiva los disparadores
  bloqueantes dentro de la misma transacción y borra respetando el orden de las
  llaves foráneas.

### 11.3 Base de datos

- **Cuentas y personas.** `AspNetUsers` está en `mpaz_matricula` y se enlaza
  con `funcionario.sso_sujeto` (y por correo como respaldo). Si cambia el
  correo, `funcionario.correo` se actualiza; la cuenta de Identity se busca
  primero por `sso_sujeto`, así que el enlace no se rompe. El esquema
  `mpaz_auth` guarda solo el emisor SSO (cuatro tablas `OpenIddict*`);
  `persona` y `credencial` son diseño y no están creadas.
- **Conteos.** El esquema tiene 46 tablas, 3 vistas, 36 secuencias, 82 llaves
  foráneas y 52 disparadores con los pasos 44 a 46 aplicados. La base del
  servidor tiene 47 tablas (suma `paso_aplicado`), 52 disparadores y 347
  comunas: las 346 oficiales más «Nos», que ya existía. Son 13 áreas de permiso
  y 107 filas en `rol_permiso`.
- **Pasos 43 a 46.** El paso 43 carga las 346 comunas (la base quedó con 347
  porque conserva «Nos», ya existente) y el 44 audita `rol`, `rol_permiso` y
  `anio_escolar`. Ambos se aplicaron en el servidor del colegio el 17-12-2026
  con respaldo previo; el 45 (escaneo de la orden opcional) y el 46 (retiro
  autorizado por nombre) ya estaban aplicados. Los comandos para recontar
  están en el bloque de base de datos.
- **Folios de ficha sin fila.** El folio se reserva al cerrar el paso 8; si el
  guardado falla, el número queda usado sin documento. Son 12 casos en la base
  de desarrollo.
- **Análisis de documentos.** `documento.estado_analisis` queda en `PENDIENTE`;
  el portal valida la extensión y la firma real del archivo al subirlo.
- **Ubicación de la base.** La base de producción está en el servidor del
  colegio (Chile), con datos en `/srv/mpaz-data/postgresql/16/main` desde el
  18-12-2026. PostgreSQL y el portal dependen del montaje de `/srv/mpaz-data`
  (`RequiresMountsFor` y `ExecStartPre=/usr/bin/mountpoint -q`). La medición
  de 2,86 s de la ficha corresponde a la base anterior en Ohio (EE. UU.); con
  la base local ya no existe ese viaje.
- **Credenciales y fuentes.** El 18-12-2026 se rotaron la clave del usuario
  `mpaz-server` y la de `mpaz_admin` (actualizada en `entorno.json`), y se
  confirmaron instalados `fontconfig` y `fonts-dejavu-core` (8 fuentes
  DejaVu). El portal quedó activo y respondió HTTP 302 local y público.
- **Respaldo.** Respaldo diario local de base y archivos con retención de 14
  días y restauración probada en el servidor el 18-12-2026. Detalle en la
  sección 11.3 de Operación. La copia externa cifrada queda pendiente de
  conversar con el colegio; Cloudflare Access se descartó para esta etapa.

### 11.4 Medicación

- El portal **no prescribe**: registra la orden que llega del médico. El TENS
  la carga con los datos y, si la tiene, el escaneo (opcional); Dirección la
  valida y solo entonces se habilita la dosis. Quien cargó la orden no puede
  validarla.
- La autorización de paracetamol es un campo de la ficha: no vence, no se
  revoca y no avisa.
- El protocolo TENS se aprobó el 10-12-2026 y la medicación está habilitada por
  configuración (`Medicacion:Habilitada=true`).

### 11.5 Publicación vigente

- **21-12-2026:** se publicó el commit `58cc34a` (publicación
  `20261221T174053Z`) con la eliminación de alumnos con motivo, el egreso en
  una ventana modal y de ancho completo, las tarjetas separadas de la ficha y
  los enlaces al portal institucional. No hubo pasos SQL pendientes.
- **Cerrar sesión** redirige a `https://portal.empaz.cl/login`, y la barra
  superior incluye el enlace **Ir al panel** (`https://portal.empaz.cl/panel`).
