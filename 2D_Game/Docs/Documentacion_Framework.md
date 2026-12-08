# Documentación del proyecto: uso de los frameworks

**Proyecto:** Juegardo, un juego de plataformas 2D con cuentas, partidas guardadas y ranking online
**Fecha:** 8 de diciembre de 2026 (primera versión: 13 de noviembre de 2026)

| Parte | Framework | Carpeta |
|---|---|---|
| Servidor (API REST) | **ASP.NET Core 8** con **Entity Framework Core 8** y base de datos **SQLite** | `Servidor/` |
| Cliente (el juego) | **Unity 6** (`6000.6.7f1`) con C# | `Assets/` |

El juego llama a la API por HTTP y envía y recibe JSON. La API guarda los datos en la base de datos.

```
Juego (Unity)  ──HTTP + JSON──►  API REST (ASP.NET Core)  ──EF Core──►  SQLite (juegardo.db)
 ApiClient.cs                     Controllers/                           Usuarios, Partidas,
                                                                         Puntuaciones
```

**Cambios desde la primera versión (13 de noviembre)**

- **Gráficos nuevos en alta resolución**, en estilo cartoon, dibujados por código con un pequeño
  motor de dibujo vectorial (apartado 5.7).
- **Botón SALIR** en el menú principal (apartado 5.2).
- **Inicio de sesión de administrador** con un panel para cambiar la partida: sacar power-ups y
  enemigos, cambiar de mundo y ajustar puntos, monedas y vidas (apartado 8.4).
- **Scripts ordenados por carpetas** dentro de `Assets/Scripts` (apartado 5.2).
- `Jugar.bat` **cierra el servidor solo** al cerrar el juego, y lo genera `BuildGame.cs` (apartado 9).
- Corregidos: la línea del HUD salía cortada a 1080p, y en RANKING el aviso del servidor apagado
  se dibujaba encima del texto de ayuda.

**Capturas de pantalla.** Están en la carpeta `capturas/`. Las capturas 02 y 19 a 24 son de esta
versión. El resto (03 a 18) se hicieron el 13 de noviembre de 2026, antes del cambio de gráficos:
los sprites se ven pixelados, pero los menús, los mensajes y el funcionamiento que muestran no han
cambiado. Se hicieron con el `.exe` del juego y el servidor compilado (apartado 9), en una base de
datos nueva. Los jugadores `ana`, `luis` y `marta` son datos de ejemplo para que el ranking no
saliera vacío. El texto "Development Build" de la esquina lo pone Unity en las builds de
desarrollo (apartado 9.2).

**Contenido de la entrega (`Juegardo.zip`)**

```
Juegardo/
├── Documentacion_Framework.md   Este documento
├── capturas/                    Capturas de pantalla
├── Codigo/                      Código fuente (la carpeta 2D_Game del repositorio)
│   ├── Assets/, Packages/, ProjectSettings/   Proyecto de Unity (abrir esta carpeta con Unity Hub)
│   ├── Servidor/                API REST en ASP.NET Core (arrancar con iniciar-servidor.bat)
│   ├── Docs/                    Esta documentación y Resultado_Aprendizaje_1.md
│   └── README.md                Estructura del proyecto, carpeta por carpeta
└── Juego/                       Juego compilado: doble clic en Jugar.bat (no necesita Unity ni .NET)
```

`Juego/` es la carpeta que en el proyecto se genera en `Build/Juegardo` (apartado 9).

**Índice**

- **Parte 1. Servidor: ASP.NET Core**
  1. Dónde se realiza cada acción o funcionalidad
  2. Proceso de creación de una nueva ruta o servicio de la API
  3. Configuración de la conexión a la base de datos
  4. Configuración de la seguridad con los recursos del framework
- **Parte 2. Cliente: Unity**
  5. Componentes de la aplicación
  6. Proceso de creación de un nuevo componente
  7. Adaptación de la interfaz tras una petición a la API
  8. Seguridad en el cliente: sesión, servicios protegidos y administrador
- **Parte 3. Ejecución**
  9. Cómo crear y ejecutar el .exe

---

# Parte 1. Servidor: ASP.NET Core

## 1. Dónde se realiza cada acción o funcionalidad

### 1.1 Estructura del proyecto

ASP.NET Core sigue el patrón **MVC sin vistas** (solo API). Cada carpeta tiene una función:

| Archivo / carpeta | Qué se hace ahí |
|---|---|
| `JuegardoApi.csproj` | Proyecto: versión de .NET (`net8.0`) y paquetes NuGet (JwtBearer, EF Core SQLite, EF Core Design) |
| `Program.cs` | **Punto de entrada.** Registra los servicios en el contenedor de dependencias y monta el pipeline de middleware |
| `appsettings.json` | Configuración: cadena de conexión, JWT, CORS y logs |
| `appsettings.Development.json` | Configuración que solo se aplica en el entorno de desarrollo |
| `Properties/launchSettings.json` | Perfiles de arranque: `http` (puerto 5080) y `https` (7080) |
| `Controllers/` | **Controladores:** definen las rutas y qué hace cada una |
| `Dtos/` | Datos que entran y salen de la API, con sus validaciones |
| `Models/` | Entidades: cada clase es una tabla de la base de datos |
| `Data/JuegardoDbContext.cs` | Contexto de EF Core: tablas, relaciones e índices |
| `Migrations/` | Migraciones generadas con `dotnet ef` |
| `Middleware/` | Middleware propio: errores, logs y cabeceras de seguridad |
| `Services/` | Servicios propios: creación del token JWT, opciones de JWT y lectura del usuario del token |
| `iniciar-servidor.bat` | Arranca el servidor |

### 1.2 Recorrido de una petición

Cuando llega una petición, por ejemplo `POST /api/partidas`, pasa por estos pasos:

```
Petición HTTP
  │
  ▼  Kestrel (servidor web de ASP.NET Core)
  │
  ▼  Pipeline de middleware (Program.cs, líneas 100-111), en este orden:
  │    ErrorHandling → RequestLogging → SecurityHeaders → [HSTS + HTTPS] → CORS
  │    → RateLimiter → Authentication → Authorization
  │
  ▼  Enrutado (app.MapControllers): elige el controlador y el método según [Route] y [HttpPost]
  │
  ▼  Model binding + validación ([ApiController]): convierte el JSON en un DTO y comprueba
  │    sus atributos. Si algo falla, responde 400 sin llegar a entrar en el método
  │
  ▼  Método del controlador (PartidasController.Crear)
  │    └─► JuegardoDbContext (EF Core) ─► SQLite
  │
  ▼  Respuesta JSON con su código de estado (201 Created)
```

### 1.3 Dónde está cada funcionalidad de la API

| Funcionalidad | Ruta | Dónde se hace | Lo llama el juego desde |
|---|---|---|---|
| Registrarse | `POST /api/auth/registro` | `AuthController.Registrar` | `ApiClient.Register` |
| Iniciar sesión | `POST /api/auth/login` | `AuthController.Login` | `ApiClient.Login` |
| Ver el perfil | `GET /api/auth/yo` | `AuthController.Perfil` | — |
| Listar mis partidas | `GET /api/partidas` | `PartidasController.Listar` | `ApiClient.GetLatestSave` |
| Ver una partida | `GET /api/partidas/{id}` | `PartidasController.Obtener` | — |
| Guardar una partida nueva | `POST /api/partidas` | `PartidasController.Crear` | `ApiClient.SaveGame` |
| Sobrescribir una partida | `PUT /api/partidas/{id}` | `PartidasController.Actualizar` | `ApiClient.SaveGame` |
| Borrar una partida | `DELETE /api/partidas/{id}` | `PartidasController.Borrar` | — |
| Ver el ranking | `GET /api/puntuaciones?top=10` | `PuntuacionesController.Ranking` | `ApiClient.GetRanking` |
| Enviar una puntuación | `POST /api/puntuaciones` | `PuntuacionesController.Registrar` | `ApiClient.SubmitScore` |

Las rutas marcadas con "—" no las usa el juego, pero se pueden probar con `curl` o Postman.

**La API funcionando.** Peticiones reales con `curl`: registro (`201` con el token), ruta protegida
sin token (`401`), datos no válidos (`400`), guardar y listar partidas con token (`201` y `200`) y
el ranking público con las cabeceras de seguridad:

![Peticiones reales a la API](capturas/15_api_peticiones.png)

**Cada petición queda registrada** en la consola del servidor por `RequestLoggingMiddleware`, con
el método, la ruta, el código de respuesta y el tiempo. Al final se ven los `401` de los inicios de
sesión fallidos y los `429` del límite de intentos (apartado 4.5):

![Log de peticiones del servidor](capturas/17_servidor_log.png)

### 1.4 Dónde se hacen las tareas comunes

| Tarea | Dónde |
|---|---|
| Registrar los servicios (inyección de dependencias) | `Program.cs`, líneas 17-90 |
| Montar el pipeline de middleware | `Program.cs`, líneas 100-113 |
| Crear la base de datos y aplicar migraciones al arrancar | `Program.cs`, líneas 95-96 (`Database.Migrate()`) |
| Validar los datos de entrada | Atributos en `Dtos/` (`[Required]`, `[StringLength]`, `[Range]`...) |
| Dar a los errores de validación el formato `{ "mensaje": "..." }` | `Program.cs`, líneas 79-90 (`InvalidModelStateResponseFactory`) |
| Guardar y comprobar contraseñas | `AuthController` con `IPasswordHasher<Usuario>` |
| Crear el token JWT | `Services/TokenService.cs` |
| Saber qué usuario hace la petición | `Services/ClaimsPrincipalExtensions.cs` (`User.UsuarioId()`) |
| Capturar errores no controlados | `Middleware/ErrorHandlingMiddleware.cs` |
| Registrar cada petición en el log | `Middleware/RequestLoggingMiddleware.cs` |
| Añadir cabeceras de seguridad | `Middleware/SecurityHeadersMiddleware.cs` |

### 1.5 Inyección de dependencias

Los controladores no crean sus dependencias: las piden en el **constructor** y ASP.NET Core se
las pasa. Primero hay que registrarlas en `Program.cs`:

```csharp
builder.Services.AddDbContext<JuegardoDbContext>(...);                              // Scoped
builder.Services.AddSingleton<TokenService>();                                      // Singleton
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>(); // Singleton
```

```csharp
public class AuthController(JuegardoDbContext db, IPasswordHasher<Usuario> hasher, TokenService tokens) : ControllerBase
```

- **Scoped** (el `DbContext`): se crea uno nuevo para cada petición y se descarta al terminar.
- **Singleton** (`TokenService`, `PasswordHasher`): se crea uno solo para toda la aplicación,
  porque no guardan datos de ninguna petición.

---

## 2. Proceso de creación de una nueva ruta o servicio de la API

Hay dos casos: añadir una ruta a un recurso que ya existe, o crear un recurso nuevo con su
propia tabla. Los dos ejemplos de este apartado **no están en el proyecto**: solo sirven para
explicar el proceso.

### 2.1 Caso A: nueva ruta en un controlador que ya existe

**Ejemplo:** `GET /api/puntuaciones/mias`, que devuelve las 10 mejores puntuaciones del usuario.

**Paso 1.** Añadir el método a `Controllers/PuntuacionesController.cs`:

```csharp
// GET /api/puntuaciones/mias
[HttpGet("mias")]          // se suma a la ruta del controlador: api/puntuaciones + mias
[Authorize]                // solo con sesión iniciada
public async Task<ActionResult<List<PuntuacionDto>>> Mias()
{
    int usuarioId = User.UsuarioId();               // el usuario sale del token, no de la petición
    string nombre = User.Identity?.Name ?? "";
    var mias = await db.Puntuaciones
        .Where(p => p.UsuarioId == usuarioId)
        .OrderByDescending(p => p.Puntos)
        .Take(10)
        .ToListAsync();
    return mias.Select((p, i) => new PuntuacionDto(i + 1, nombre, p.Puntos, p.Nivel, p.Fecha)).ToList();
}
```

Cómo se forma la ruta:

- `[Route("api/puntuaciones")]` en la clase pone la parte común.
- `[HttpGet("mias")]` añade el resto y dice qué verbo HTTP atiende.
- Los parámetros se marcan en la plantilla de la ruta, por ejemplo `[HttpGet("{id:int}")]` con un
  argumento `int id` en el método. Los de la URL se indican con `[FromQuery]`, como `top` en `Ranking`.
- Los datos del cuerpo se reciben en un DTO, como `PartidaEntradaDto datos`.

**Paso 2.** Devolver el código de estado correcto con los métodos de `ControllerBase`:

| Método | Código |
|---|---|
| `Ok(...)` o devolver el objeto directamente | 200 |
| `CreatedAtAction(...)` / `Created(...)` | 201, con la cabecera `Location` |
| `NoContent()` | 204 |
| `NotFound(new ErrorDto("..."))` | 404 |
| `Conflict(new ErrorDto("..."))` | 409 |
| `Unauthorized(new ErrorDto("..."))` | 401 |

**Paso 3.** Arrancar el servidor y probar la ruta:

```bash
curl http://localhost:5080/api/puntuaciones/mias -H "Authorization: Bearer <token>"
```

No hay que registrar nada más: `app.MapControllers()` encuentra la ruta nueva al arrancar.

### 2.2 Caso B: recurso nuevo con su propia tabla

**Ejemplo:** logros del jugador, en `/api/logros`.

**Paso 1. Modelo:** crear `Models/Logro.cs`. Cada propiedad será una columna; `Id` es la clave
primaria y `UsuarioId` la clave ajena.

```csharp
namespace JuegardoApi.Models;

public class Logro
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    public string Nombre { get; set; } = "";
    public DateTime Fecha { get; set; }
}
```

**Paso 2. Contexto:** registrar la tabla en `Data/JuegardoDbContext.cs` y configurar su relación:

```csharp
public DbSet<Logro> Logros => Set<Logro>();

// dentro de OnModelCreating:
modelBuilder.Entity<Logro>(logro =>
{
    logro.Property(l => l.Nombre).HasMaxLength(40);
    logro.HasOne(l => l.Usuario).WithMany().HasForeignKey(l => l.UsuarioId).OnDelete(DeleteBehavior.Cascade);
});
```

**Paso 3. Migración:** desde la carpeta `Servidor/`:

```bash
dotnet tool restore                      # instala dotnet-ef (herramienta local de .config/dotnet-tools.json)
dotnet ef migrations add AnadirLogros     # genera el código que crea la tabla en Migrations/
```

No hace falta ejecutar `dotnet ef database update`: el servidor aplica las migraciones pendientes al
arrancar. Si no tienes .NET instalado, sirve el que trae Unity:
`"C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Data\DotNetSdk\dotnet.exe"`.

**Paso 4. DTOs:** crear `Dtos/LogroDtos.cs`, con lo que entra (y sus validaciones) y lo que sale.
Así nunca se devuelve la entidad directamente.

```csharp
public class LogroEntradaDto
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(40, ErrorMessage = "El nombre puede tener como mucho 40 caracteres.")]
    public string Nombre { get; set; } = "";
}

public record LogroDto(int Id, string Nombre, DateTime Fecha);
```

**Paso 5. Controlador:** crear `Controllers/LogrosController.cs`:

```csharp
[ApiController]
[Route("api/logros")]
[Authorize]
public class LogrosController(JuegardoDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<LogroDto>>> Listar()
    {
        int usuarioId = User.UsuarioId();
        return await db.Logros
            .Where(l => l.UsuarioId == usuarioId)
            .Select(l => new LogroDto(l.Id, l.Nombre, l.Fecha))
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<LogroDto>> Crear(LogroEntradaDto datos)
    {
        var logro = new Logro { UsuarioId = User.UsuarioId(), Nombre = datos.Nombre, Fecha = DateTime.UtcNow };
        db.Logros.Add(logro);
        await db.SaveChangesAsync();
        return Created($"/api/logros/{logro.Id}", new LogroDto(logro.Id, logro.Nombre, logro.Fecha));
    }
}
```

**Paso 6. Probarlo** con `curl` o Postman, como en el caso A.

**Paso 7. Usarlo desde el juego:** añadir un método a `Assets/Scripts/Network/ApiClient.cs` que llame a
`Send("GET", "logros", ...)`. Ver el apartado 6.

### 2.3 Crear un servicio propio

Si una lógica se usa en varios controladores, se saca a una clase en `Services/`. Así se hizo con
`TokenService`. Los pasos son:

1. **Crear la clase**, por ejemplo `Services/LogroService.cs`, que pida lo que necesite en el
   constructor (`JuegardoDbContext db`, etc.).
2. **Registrarla en `Program.cs`**, antes de `builder.Build()`. Si usa el `DbContext` tiene que ser
   `AddScoped`, porque el contexto es Scoped y no puede usarse desde un Singleton:

   ```csharp
   builder.Services.AddScoped<LogroService>();
   ```

3. **Pedirla en el constructor** del controlador que la use:
   `public class LogrosController(JuegardoDbContext db, LogroService logros) : ControllerBase`.

### 2.4 Resumen de qué se toca en cada caso

| Qué se quiere hacer | Archivos que hay que cambiar |
|---|---|
| Nueva ruta en un recurso que ya existe | El controlador (y un DTO si recibe datos nuevos) |
| Nuevo recurso con tabla | `Models/`, `Data/JuegardoDbContext.cs`, migración nueva, `Dtos/`, `Controllers/` |
| Nuevo servicio | `Services/` y `Program.cs` |
| Usarlo desde el juego | `Assets/Scripts/Network/ApiClient.cs` y el componente que muestre el resultado |

---

## 3. Configuración de la conexión a la base de datos

### 3.1 Piezas que intervienen

| Pieza | Dónde | Para qué |
|---|---|---|
| Paquete `Microsoft.EntityFrameworkCore.Sqlite` 8.0.11 | `JuegardoApi.csproj` | Proveedor de EF Core para SQLite |
| Paquete `Microsoft.EntityFrameworkCore.Design` 8.0.11 | `JuegardoApi.csproj` | Necesario para generar migraciones |
| Herramienta `dotnet-ef` | `.config/dotnet-tools.json` | Comandos `dotnet ef migrations ...` |
| Cadena de conexión | `appsettings.json` | Dónde está la base de datos |
| Registro del contexto | `Program.cs`, líneas 22-25 | Conecta EF Core con SQLite |
| Contexto | `Data/JuegardoDbContext.cs` | Tablas, relaciones, índices y conversiones |
| Migraciones | `Migrations/` | Crean y actualizan las tablas |

### 3.2 Cadena de conexión

En `appsettings.json`:

```json
"ConnectionStrings": {
  "Juegardo": "Data Source=juegardo.db"
}
```

SQLite guarda toda la base de datos en un archivo, `juegardo.db`. No hace falta instalar ni
arrancar ningún servidor de base de datos, ni poner usuario o contraseña.

### 3.3 Registro en `Program.cs`

```csharp
var conexion = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Juegardo"));
if (conexion.DataSource != ":memory:" && !Path.IsPathRooted(conexion.DataSource))
    conexion.DataSource = Path.Combine(builder.Environment.ContentRootPath, conexion.DataSource);
builder.Services.AddDbContext<JuegardoDbContext>(options => options.UseSqlite(conexion.ToString()));
```

1. `GetConnectionString("Juegardo")` lee la cadena de la sección `ConnectionStrings`.
2. Si la ruta es relativa, se completa con la carpeta del proyecto (`ContentRootPath`). Así la base
   de datos siempre está en `Servidor/juegardo.db`, aunque el servidor se arranque desde otra carpeta.
3. `AddDbContext` registra el contexto en la inyección de dependencias con `UseSqlite`. Se crea
   un contexto, con su conexión, para cada petición.

### 3.4 Creación de las tablas al arrancar

```csharp
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<JuegardoDbContext>().Database.Migrate();
```

Al arrancar, el servidor crea `juegardo.db` si no existe y aplica las migraciones que falten.
Hay dos migraciones:

1. `CrearUsuariosYPartidas`: tablas `Usuarios` y `Partidas`.
2. `AnadirPuntuaciones`: tabla `Puntuaciones`.

Arranque del servidor con una base de datos nueva. EF Core aplica las dos migraciones y después el
servidor empieza a escuchar en `http://localhost:5080`, en el entorno `Development`:

![Arranque del servidor aplicando las migraciones](capturas/01_servidor_arranque.png)

### 3.5 Modelo de datos (`JuegardoDbContext.OnModelCreating`)

```
Usuarios                        Partidas                      Puntuaciones
─────────────────────           ─────────────────────         ─────────────────────
Id (PK)                 1 ──┬─< UsuarioId (FK)                Id (PK)
NombreUsuario (único)       │   Id (PK)                 ┌───< UsuarioId (FK)
ContrasenaHash              │   Nivel, Puntos           │     Puntos (índice)
FechaRegistro               │   Monedas, Vidas          │     Nivel, Fecha
                            │   FechaGuardado           │
                            └───────────────────────────┘
```

| Configuración | Para qué |
|---|---|
| `NombreUsuario`: máximo 20 caracteres, índice único y `UseCollation("NOCASE")` | No puede haber dos usuarios iguales, y "Daniel" y "daniel" cuentan como el mismo |
| Relaciones con `OnDelete(DeleteBehavior.Cascade)` | Si se borra un usuario, se borran sus partidas y puntuaciones |
| Índice en `(UsuarioId, FechaGuardado)` | Listar las partidas de un usuario por fecha es rápido |
| Índice en `Puntos` | El ranking ordena por puntos sin recorrer toda la tabla |
| Conversor de fechas a UTC | SQLite no guarda la zona horaria, así que las fechas se leen marcadas como UTC |

### 3.6 Cambiar la conexión sin tocar el código

ASP.NET Core lee la configuración de varias fuentes. Si un valor está en varias, se usa el de la
última de esta lista:

1. `appsettings.json`
2. `appsettings.{Entorno}.json` (por ejemplo `appsettings.Development.json`)
3. Variables de entorno
4. Argumentos de la línea de comandos

Por ejemplo, para usar otro archivo de base de datos basta con una variable de entorno. El `__`
sustituye al `:` de las secciones:

```bat
set ConnectionStrings__Juegardo=Data Source=C:\datos\juegardo.db
```

### 3.7 Otros detalles

- **Cambiar de motor de base de datos:** habría que cambiar el paquete (por ejemplo
  `Microsoft.EntityFrameworkCore.SqlServer`), cambiar `UseSqlite` por `UseSqlServer` y volver a
  generar las migraciones. Los controladores no cambian, porque solo usan EF Core.
- **El archivo de la base de datos no se sube al repositorio:** `Servidor/.gitignore` excluye `*.db`.
- **Logs de SQL:** en `appsettings.json`, `Microsoft.EntityFrameworkCore.Database.Command` está en
  `Warning` para no llenar la consola. Si se pone en `Information`, se ve cada consulta SQL.

---

## 4. Configuración de la seguridad con los recursos del framework

### 4.1 Recursos usados

| Recurso de ASP.NET Core | Dónde se configura | Qué protege |
|---|---|---|
| Autenticación JWT Bearer (`AddAuthentication().AddJwtBearer`) | `Program.cs`, líneas 37-60 | Identifica al usuario en cada petición |
| Autorización (`AddAuthorization`, `[Authorize]`, `[AllowAnonymous]`) | `Program.cs`, línea 61, y controladores | Qué rutas necesitan sesión |
| `PasswordHasher<T>` (de ASP.NET Core Identity) | `Program.cs`, línea 35, y `AuthController` | Guarda las contraseñas como hash |
| Rate limiting (`AddRateLimiter`, `[EnableRateLimiting]`) | `Program.cs`, líneas 64-72, y `AuthController` | Ataques de fuerza bruta en login y registro |
| CORS (`AddCors`, `UseCors`) | `Program.cs`, líneas 75-77 y 108 | Qué webs pueden llamar a la API |
| Validación de modelos (DataAnnotations + `[ApiController]`) | `Dtos/` y `Program.cs`, líneas 79-90 | Datos de entrada no válidos |
| HSTS y redirección a HTTPS (`UseHsts`, `UseHttpsRedirection`) | `Program.cs`, líneas 103-107 | Tráfico sin cifrar |
| Entornos (`ASPNETCORE_ENVIRONMENT`) | `launchSettings.json` y `appsettings.*.json` | Separar la configuración de desarrollo de la de producción |
| Middleware propio | `Middleware/` y `Program.cs`, líneas 100-102 | Errores, cabeceras de seguridad y logs |
| Consultas de EF Core | Todos los controladores | Inyección SQL |

### 4.2 Autenticación con JWT

**Configuración.** La sección `Jwt` de `appsettings.json` se convierte en un objeto `JwtOptions`
(`Program.cs`, línea 28):

```json
"Jwt": { "Clave": "", "Emisor": "JuegardoApi", "Audiencia": "Juegardo", "MinutosValidez": 120 }
```

- **La clave no está en `appsettings.json`.** En desarrollo sale de `appsettings.Development.json`.
  En producción hay que darla con la variable de entorno `Jwt__Clave`.
- **El servidor no arranca sin una clave de al menos 32 bytes** (`Program.cs`, líneas 29-30). Así
  no se puede poner en marcha con una clave vacía o débil por error.

**Crear el token** (`Services/TokenService.cs`). Se hace al registrarse o iniciar sesión:

- Lleva el id del usuario (`sub`), su nombre (`unique_name`) y un identificador único (`jti`).
- Se firma con **HMAC-SHA256** usando la clave.
- Caduca a los `MinutosValidez` minutos (120).

**Comprobar el token** (`Program.cs`, líneas 37-60). En cada petición, `JwtBearer` comprueba:

```csharp
ValidateIssuer = true,            ValidIssuer = jwt.Emisor,       // lo ha emitido este servidor
ValidateAudience = true,          ValidAudience = jwt.Audiencia,  // es para este juego
ValidateIssuerSigningKey = true,  IssuerSigningKey = ...,         // la firma es correcta (nadie lo ha cambiado)
ValidateLifetime = true,          ClockSkew = 1 minuto,           // no ha caducado
```

Si falta el token o no es válido, el evento `OnChallenge` responde `401` con
`{ "mensaje": "Tienes que iniciar sesión." }`, en el mismo formato que el resto de errores.

### 4.3 Autorización

- `[Authorize]` en toda la clase `PartidasController`: todas las rutas de partidas necesitan sesión.
- `[Authorize]` en métodos sueltos: `AuthController.Perfil` y `PuntuacionesController.Registrar`.
- `[AllowAnonymous]` en `PuntuacionesController.Ranking`: el ranking es público.
- **Cada usuario solo accede a lo suyo.** El id se lee **del token** con `User.UsuarioId()`
  (`Services/ClaimsPrincipalExtensions.cs`), nunca de los datos que envía el cliente. Todas las
  consultas de partidas filtran por ese id (`PartidasController.BuscarPropia`). Si alguien pide
  la partida de otro usuario, recibe `404`, como si no existiera.

### 4.4 Contraseñas

Se usa `PasswordHasher<Usuario>`, la clase de **ASP.NET Core Identity**, registrada en
`Program.cs`, línea 35:

- **Registro:** `hasher.HashPassword(...)` guarda un hash **PBKDF2 con sal**. La contraseña nunca se guarda.
- **Login:** `hasher.VerifyHashedPassword(...)` la compara con el hash. Si el framework indica
  `SuccessRehashNeeded`, porque ahora usa un algoritmo más fuerte, se vuelve a calcular el hash
  y se guarda.
- **Mismo mensaje en los dos casos de error:** "Usuario o contraseña incorrectos." aparece tanto si
  el usuario no existe como si la contraseña está mal. Así no se puede averiguar qué usuarios existen.

### 4.5 Límite de intentos (rate limiting)

```csharp
options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
    context.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
    _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
```

Permite como mucho 5 intentos por minuto desde cada IP. Se aplica a login y registro con
`[EnableRateLimiting("auth")]`. Al pasarse, responde `429` con
"Demasiados intentos. Espera un minuto.".

Así lo ve el jugador tras varios intentos seguidos con una contraseña incorrecta. En la consola
del servidor se ve el cambio de `401` a `429` (captura del apartado 1.3):

![Límite de intentos superado](capturas/16_demasiados_intentos.png)

### 4.6 CORS

Solo los orígenes de `Cors:OrigenesPermitidos` pueden llamar a la API desde un navegador (por
ejemplo, si el juego se compilara para web). Además, solo se permiten las cabeceras `Content-Type`
y `Authorization` y los métodos `GET`, `POST`, `PUT` y `DELETE`.

- En producción la lista está vacía (`appsettings.json`), así que no se permite ningún origen.
- En desarrollo se permite `http://localhost:8080` (`appsettings.Development.json`).

### 4.7 Validación de los datos de entrada

Los DTOs usan atributos de `System.ComponentModel.DataAnnotations`:

| DTO | Reglas |
|---|---|
| `CredencialesDto` | Usuario obligatorio, de 3 a 20 caracteres, solo letras, números y `_`. Contraseña obligatoria, de 6 a 64 caracteres |
| `PartidaEntradaDto` | Nivel de 1 a 99, puntos de 0 a 9.999.999, monedas de 0 a 9.999, vidas de 0 a 99 |
| `PuntuacionEntradaDto` | Puntos de 0 a 9.999.999, nivel de 1 a 99 |

Con `[ApiController]`, el framework comprueba estas reglas antes de entrar en el método y responde
`400` si alguna falla. `InvalidModelStateResponseFactory` (`Program.cs`, líneas 79-90) cambia esa
respuesta para que tenga la forma `{ "mensaje": "..." }`.

### 4.8 HTTPS y entornos

- Fuera del entorno de desarrollo se activan **HSTS** (el navegador solo usará HTTPS) y la
  **redirección de HTTP a HTTPS**.
- El entorno se elige con `ASPNETCORE_ENVIRONMENT`. Los perfiles de `launchSettings.json` y
  `iniciar-servidor.bat` usan `Development`, que permite HTTP en `localhost` y carga la clave JWT
  de pruebas.
- El perfil `https` de `launchSettings.json` escucha también en `https://localhost:7080`.

### 4.9 Middleware propio de seguridad

Se registran con `app.UseMiddleware<T>()`. **El orden importa:** cada uno envuelve a los que vienen
después.

| Middleware | Qué hace |
|---|---|
| `ErrorHandlingMiddleware` (el primero) | Captura cualquier excepción, la escribe en el log y responde `500` con un mensaje genérico. Así no se muestran al cliente trazas, SQL ni rutas internas |
| `RequestLoggingMiddleware` | Registra método, ruta, código y tiempo de cada petición. No registra los cuerpos, así que las contraseñas y los tokens no quedan en el log |
| `SecurityHeadersMiddleware` | Añade `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'` y `Cache-Control: no-store` a todas las respuestas, también a las de error |

`UseAuthentication()` va antes que `UseAuthorization()`: primero se averigua quién es el usuario
y después se comprueba si puede acceder.

### 4.10 Inyección SQL

Todas las consultas se hacen con LINQ a través de EF Core, que siempre las envía con
**parámetros**. Nunca se construye SQL juntando texto, así que lo que escribe el usuario no puede
cambiar la consulta.

### 4.11 Posibles mejoras para producción

- Restringir `AllowedHosts` (ahora es `"*"`) al dominio real del servidor.
- Servir la API solo por HTTPS y cambiar la dirección del juego (`ApiClient.BaseUrl`) a `https://`.
- Guardar la clave JWT en un gestor de secretos en lugar de una variable de entorno.

---

# Parte 2. Cliente: Unity

## 5. Componentes de la aplicación

### 5.1 Cómo organiza Unity una aplicación

En Unity todo lo que hay en el juego es un **GameObject**. Un GameObject no hace nada por sí
solo: su comportamiento lo dan los **componentes** que tiene añadidos. Hay dos tipos:

- **Componentes del framework:** `Transform` (posición), `SpriteRenderer` (dibujo), `Rigidbody2D`
  (física), `BoxCollider2D` / `CapsuleCollider2D` (colisiones), `Camera`...
- **Componentes propios:** clases de C# que heredan de `MonoBehaviour`. Unity llama
  automáticamente a sus métodos del ciclo de vida: `Awake`, `Start`, `Update`, `LateUpdate`,
  `OnGUI`, `OnTriggerEnter2D`, `OnCollisionEnter2D`...

En este proyecto **el nivel se construye por código**: la escena `Assets/Scenes/SampleScene.unity`
solo tiene la cámara y la luz 2D. Al pulsar Play, el componente `Game` crea todos los GameObjects
a partir de los mapas de texto de `Worlds.cs` y les añade sus componentes con `AddComponent<T>()`.
Así no hacen falta prefabs ni imágenes: los sprites también se dibujan por código (apartado 5.7).

**Menú principal** (`MainMenu`), dibujado sobre el nivel congelado que ha construido `Game`.
Tiene cuatro opciones: JUGAR, GUARDADO, RANKING y SALIR:

![Menú principal](capturas/02_menu_principal.png)

**Inicio de partida.** `Game` construye el mundo 1 y muestra su nombre y el HUD. Se ven varios
componentes: el jugador (`PlayerController`), una babosa (`Enemy`), bloques con premio
(`BonusBlock`) y bloques de piedra (`Brick`):

![Inicio de la partida en el mundo 1](capturas/03_partida_inicio.png)

Unos segundos después, con el jugador moviéndose hacia el enemigo:

![Partida en curso](capturas/04_partida_hud.png)

### 5.2 Componentes propios (`MonoBehaviour`)

Los scripts están en `Assets/Scripts/`, agrupados en carpetas por áreas del juego. Unity no exige
ninguna organización concreta dentro de `Assets` (salvo la carpeta especial `Editor`, apartado 5.4),
así que se agrupan por temas para encontrarlos fácilmente:

| Carpeta | Contenido |
|---|---|
| `Core/` | Arranque, mundos y guardado |
| `Player/` | El jugador y sus bolas de fuego |
| `Enemies/` | Enemigos, jefe y todo lo que hace daño |
| `Level/` | Objetos del nivel: bloques, monedas, power-ups, lava, meta |
| `Art/` | Gráficos dibujados por código (apartado 5.7) |
| `UI/` | Menú principal y estilo del texto |
| `Network/` | Cliente de la API REST |
| `Admin/` | Inicio de sesión de administrador y su panel (apartado 8.4) |
| `Editor/` | Herramientas del editor (no entran en el juego compilado) |

| Componente | Carpeta | Qué hace |
|---|---|---|
| `Game.cs` | `Core/` | Componente principal. Arranca solo al pulsar Play, construye el mundo a partir de su mapa, mueve la cámara, dibuja el HUD (mundo, puntos, monedas, vidas y usuario conectado) y controla vidas, victoria, cambio de mundo y envío de la puntuación al ranking. También ofrece las acciones del panel de administrador |
| `MainMenu.cs` | `UI/` | Menú principal con sus páginas JUGAR, GUARDADO (cuenta y partidas), RANKING y SALIR (cierra el juego con `Application.Quit`; en el editor detiene el modo Play). Es la parte de la interfaz que más habla con la API |
| `AdminPanel.cs` | `Admin/` | Panel de administrador que se abre y cierra con F1 (apartado 8.4) |
| `PlayerController.cs` | `Player/` | Movimiento, salto, bolas de fuego, estados de poder (pequeño, grande, fuego, estrella) y detección de lo que toca el jugador |
| `Fireball.cs` | `Player/` | Bola de fuego del jugador |
| `Enemy.cs` | `Enemies/` | Enemigos: babosa, erizo, murciélago, rana, cactus y fantasma |
| `Boss.cs` | `Enemies/` | Jefe final con tres ataques |
| `Projectile.cs` | `Enemies/` | Proyectiles de los enemigos y del jefe |
| `Ember.cs` | `Enemies/` | Chispa que salta de los pozos de lava |
| `Hazard.cs` | `Enemies/` | Marca algo que hace daño al tocarlo y no se puede derrotar |
| `BonusBlock.cs` | `Level/` | Bloque con premio (moneda, baya, pimiento o estrella), incluido el bloque oculto |
| `Brick.cs` | `Level/` | Bloque de piedra que se rompe si el jugador es grande |
| `Coin.cs` | `Level/` | Moneda que gira y se recoge |
| `PowerUp.cs` | `Level/` | Power-ups que salen de los bloques (o del panel de administrador) y se mueven por el nivel. `PowerUp.Spawn` los crea |
| `Goal.cs` | `Level/` | Gema del final del nivel |
| `Lava.cs` | `Level/` | Superficie de lava (muerte instantánea) |

### 5.3 Clases de apoyo (no son componentes)

| Clase | Carpeta | Qué hace |
|---|---|---|
| `ApiClient.cs` | `Network/` | **Cliente de la API REST.** Gestiona la sesión (token JWT) y hace todas las peticiones al servidor |
| `SaveSystem.cs` | `Core/` | Guarda una copia local de la partida en `partida.json` (`SaveData`) |
| `Worlds.cs` | `Core/` | Mapas de texto de los cuatro mundos y su tema (pradera, desierto, cueva, castillo) |
| `ArtCanvas.cs` | `Art/` | Motor de dibujo vectorial: formas, degradados, contornos y brillos (apartado 5.7) |
| `SpriteBook.cs` | `Art/` | Todos los dibujos del juego, hechos con `ArtCanvas` |
| `PixelArt.cs` | `Art/` | Convierte cada dibujo en un `Sprite` de Unity la primera vez que se usa y lo guarda en caché |
| `AdminMode.cs` | `Admin/` | Comprueba las credenciales de administrador (apartado 8.4) |
| `Mover.cs` | `Level/` | Colisiones con el mapa para objetos que se mueven solos |
| `TextDrawing.cs` | `UI/` | Estilo común de los textos del HUD y del menú |

### 5.4 Scripts de editor (`Assets/Scripts/Editor/`)

Solo se ejecutan dentro del editor de Unity y no entran en el juego compilado.

| Script | Qué hace |
|---|---|
| `LevelPreview.cs` | Muestra el mundo en la vista Scene sin pulsar Play (menú **Juegardo**) |
| `NetworkSettings.cs` | Permite HTTP solo en el editor y en las builds de desarrollo (ver apartado 8) |
| `BuildGame.cs` | Crea el `.exe` y el lanzador `Jugar.bat` (menú **Juegardo → Crear .exe para Windows**, ver apartado 9) |

### 5.5 Recursos del framework que se usan

| Recurso de Unity | Para qué |
|---|---|
| `MonoBehaviour` y su ciclo de vida | Todos los componentes del juego |
| `[RuntimeInitializeOnLoadMethod]` | Arrancar `Game` automáticamente al cargar la escena |
| Física 2D (`Rigidbody2D`, colliders, triggers) | Movimiento, colisiones y recogida de objetos |
| Input System (`Keyboard.current`) | Teclado y mando |
| IMGUI (`OnGUI`, `GUI.TextField`, `GUI.PasswordField`) | HUD y menús |
| Corrutinas (`StartCoroutine`, `IEnumerator`) | Peticiones a la API sin congelar el juego |
| `UnityWebRequest` | Llamadas HTTP a la API |
| `JsonUtility` | Convertir objetos a JSON y al revés |
| `Application.persistentDataPath` | Ruta del guardado local |
| `Texture2D` (`SetPixelData`, mipmaps) y `Sprite.Create` | Convertir los dibujos hechos por código en sprites (apartado 5.7) |
| `Application.Quit` | Botón SALIR del menú |
| `PlayerSettings` y `BuildPipeline` (desde el editor) | Configuración de la red y creación del `.exe` |

### 5.6 Relación entre los componentes

```
Game  (se crea solo al pulsar Play)
 ├── MainMenu ───────────────► ApiClient ──HTTP/JSON──► Servidor ASP.NET Core
 │    └── admin ─► AdminMode            ▲
 ├── AdminPanel (F1) ─► Game.Admin...   │ SubmitScore al terminar la partida
 ├── Level (GameObject)                 │ (no se envía en modo administrador)
 │    ├── Player: PlayerController      │
 │    ├── Enemy, Boss, Coin, Goal...    │
 │    └── BonusBlock ─► PowerUp         │
 └── HUD (OnGUI) ───────────────────────┘ muestra el usuario conectado (o ADMIN)

Todos los sprites ─► PixelArt ─► SpriteBook ─► ArtCanvas
```

### 5.7 Gráficos dibujados por código

El juego no tiene ni una imagen: todos los sprites se dibujan por código al arrancar. Se hace en
tres capas, en la carpeta `Assets/Scripts/Art/`:

| Capa | Qué hace |
|---|---|
| `ArtCanvas.cs` | Un pequeño **motor de dibujo vectorial** en C# puro, sin nada de Unity. Las formas (círculos, elipses, cajas redondeadas, polígonos, estrellas, trazos que se estrechan) se definen como *funciones de distancia con signo*: para cada píxel dicen a qué distancia está del borde. Eso da bordes suaves (antialias) a cualquier resolución, y permite unir, restar, engordar o difuminar formas. Pinta con colores lisos, degradados lineales y radiales, contornos, brillos y texturas de ruido que encajan entre baldosas vecinas |
| `SpriteBook.cs` | **Todos los dibujos del juego**: héroe (pequeño, grande y de fuego, con su paso de andar), enemigos, jefe, objetos, bloques y el suelo de cada mundo. Estilo cartoon: contorno oscuro, degradados y brillo arriba a la izquierda |
| `PixelArt.cs` | El puente con Unity. Cada propiedad (`PixelArt.Hero`, `PixelArt.Coin`...) pide su dibujo a `SpriteBook` la primera vez, lo copia a una `Texture2D` con mipmaps y crea el `Sprite` con `Sprite.Create`. Después lo guarda en caché. `PixelArt.Prewarm()`, llamado al arrancar, prepara los que pueden aparecer en mitad de una partida (power-ups, héroe grande...) para que no haya tirones |

Detalles importantes:

- **Resolución:** 128 píxeles por casilla (antes eran 16). Los mipmaps hacen que se vean suaves
  también en pantallas pequeñas.
- **Mismo tamaño en el mundo:** cada sprite mide en el juego exactamente lo mismo que los antiguos,
  así que las colisiones y la jugabilidad no cambiaron al cambiar los gráficos.
- **Baldosas sin cortes:** las texturas del suelo (tierra, arena, roca, ladrillo, lava) se repiten
  cada casilla, así que las baldosas vecinas encajan sin que se vea la unión. Las baldosas de la
  superficie miden 1 × 1,25 casillas para que la hierba y el musgo sobresalgan por arriba.
- **Como `ArtCanvas` y `SpriteBook` no usan Unity**, se pueden compilar en un programa de consola
  de .NET para ver los sprites como PNG sin abrir el editor. Así se hizo esta hoja de sprites:

![Todos los sprites del juego](capturas/23_sprites.png)

Los personajes de cerca (héroe pequeño, grande, de fuego y el jefe final):

![Personajes](capturas/24_personajes.png)

---

## 6. Proceso de creación de un nuevo componente

Como el nivel se construye por código, crear un componente nuevo tiene dos partes:
escribir el `MonoBehaviour` y decirle a `Game` cuándo crearlo. Como ejemplo se usa un
**muelle** que lanza al jugador hacia arriba. Este ejemplo no está en el proyecto: solo sirve
para explicar el proceso.

### Paso 1: crear el script

En Unity: **Project → Assets/Scripts/Level → clic derecho → Create → MonoBehaviour Script**
(un muelle es un objeto del nivel, así que va en la carpeta `Level/`), y se le da el nombre `Spring`. **El nombre del archivo tiene que ser igual que el de la clase**, porque
si no Unity no puede añadirlo como componente.

```csharp
using UnityEngine;

// A spring: the player bounces high when landing on it.
public class Spring : MonoBehaviour
{
    public float Force = 22f;

    // Called by PlayerController when the player touches the spring.
    public void Launch(Rigidbody2D body)
    {
        body.linearVelocity = new Vector2(body.linearVelocity.x, Force);
    }
}
```

Los campos `public` aparecen en el Inspector de Unity y se pueden ajustar sin tocar el código.

### Paso 2: darle un aspecto

Dibujarlo en `SpriteBook.cs` con las formas de `ArtCanvas`, igual que `Coin` o `Gem`, y publicarlo
en `PixelArt.cs` con una línea (apartado 5.7):

```csharp
// SpriteBook.cs: a red spring on a gray base (1 x 1 tile).
public static ArtCanvas Spring()
{
    var c = New(1f, 1f);
    Shaded(c, Shape.Rect(0.15f, 0.02f, 0.85f, 0.16f, 0.04f), Hex("#9aa0b5"));   // base
    for (int i = 0; i < 3; i++)                                                    // coils
        Shaded(c, Shape.Capsule(0.25f, 0.22f + i * 0.12f, 0.75f, 0.26f + i * 0.12f, 0.035f), Hex("#e8333f"), 0.02f);
    Shaded(c, Shape.Rect(0.1f, 0.58f, 0.9f, 0.7f, 0.04f), Hex("#ffc22e"));       // top plate
    return c;
}

// PixelArt.cs
public static Sprite Spring => Get("Spring", SpriteBook.Spring);
```

`Shaded` dibuja la forma con contorno, degradado y brillo, así que el objeto nuevo tiene el mismo
estilo que el resto sin hacer nada más.

### Paso 3: ponerlo en el mapa

1. Elegir un carácter libre para el mapa, por ejemplo `J`, y añadirlo a la leyenda de `Worlds.cs`.
2. En `Game.BuildLevel()`, añadir el caso al `switch` que recorre el mapa:

```csharp
case 'J': SpawnSpring(pos); break;
```

3. Crear el método que monta el GameObject con sus componentes, igual que `SpawnCoin` o `SpawnGoal`:

```csharp
void SpawnSpring(Vector2 pos)
{
    var go = Tile(pos, PixelArt.Spring, "Spring", 3);   // GameObject + SpriteRenderer
    var box = go.AddComponent<BoxCollider2D>();         // collider del framework
    box.isTrigger = true;
    go.AddComponent<Spring>();                          // nuestro componente
}
```

### Paso 4: conectarlo con los demás componentes

Los componentes se encuentran entre sí con `TryGetComponent`. En `PlayerController.OnTriggerEnter2D`
ya se hace así con las monedas, los power-ups y la gema, así que solo hay que añadir una línea:

```csharp
else if (other.TryGetComponent(out Spring spring)) spring.Launch(body);
```

### Paso 5: probarlo

Pulsar **Play**. Para ver el componente sin jugar, el menú **Juegardo** del editor muestra el mundo en la
vista Scene, gracias a `LevelPreview.cs`.

### Alternativa: añadirlo desde el editor

También se puede arrastrar el script a un GameObject de la escena o usar **Add Component** en el
Inspector. En este proyecto no se hace así porque los niveles se generan por código, pero el
script sería el mismo.

### Si el componente usa la API

Si el componente nuevo necesita datos del servidor, no hace la petición él mismo:

1. Se añade un método a `ApiClient` que llama a `Send(...)` con el verbo y la ruta, y devuelve
   el resultado por un callback. La ruta tiene que existir en el servidor (apartado 2).
2. El componente lo llama con `StartCoroutine(ApiClient.MiMetodo(..., (resultado, error) => { ... }))`
   y actualiza la interfaz en el callback (ver apartado 7).

---

## 7. Adaptación de la interfaz tras una petición a la API

### 7.1 Cómo funciona

Las peticiones las hace `ApiClient` con `UnityWebRequest` dentro de una **corrutina**, así que el
juego sigue dibujándose mientras espera la respuesta. Cuando llega la respuesta, `ApiClient`
llama a un **callback** con dos posibles resultados:

- `error == null` → la petición fue bien y se reciben los datos ya convertidos desde JSON.
- `error != null` → se recibe el mensaje de error. Si el servidor responde `{ "mensaje": "..." }`,
  se usa ese texto. Si no se puede conectar, el mensaje es "No se puede conectar con el servidor...".

La interfaz se dibuja con `OnGUI`, que Unity llama en cada frame. Por eso, para cambiar lo que se
ve, **basta con cambiar las variables de estado** (`info`, `notice`, `rankingLines`, `page`...):
en el siguiente frame la interfaz ya aparece actualizada.

### 7.2 Mientras se espera la respuesta (todas las peticiones)

`MainMenu.Run()` cuenta las peticiones en curso (`pendingRequests`). Mientras hay alguna:

- se muestra **"Conectando con el servidor..."** debajo de las opciones;
- se ignoran el teclado y los clics (`Busy`), para que no se envíe la misma petición dos veces.

### 7.3 Iniciar sesión o registrarse: `POST /api/auth/login` y `POST /api/auth/registro`

`MainMenu.OnLoggedIn`:

| Respuesta | Cómo cambia la interfaz |
|---|---|
| Correcta | Se borra el campo de contraseña, se pasa a la página **GUARDADO** y aparece en verde "Sesión iniciada como *usuario*". El HUD de la partida muestra el nombre arriba a la derecha |
| `401` | Aparece en rojo "Usuario o contraseña incorrectos." y se sigue en la página de cuenta |
| `409` | Aparece en rojo "Ese nombre de usuario ya existe." |
| `400` | Aparece en rojo el error de validación del servidor (por ejemplo, la longitud de la contraseña) |
| `429` | Aparece en rojo "Demasiados intentos. Espera un minuto." (captura en el apartado 4.5) |
| *(sin petición)* usuario y contraseña de administrador | No se llama a la API: empieza la partida con el panel de administrador abierto (apartado 8.4) |

**Antes de la petición.** Al entrar en GUARDADO sin sesión se abre la página **CUENTA**:

![Página de cuenta sin sesión](capturas/05_cuenta_sin_sesion.png)

**Respuesta `401`:** usuario o contraseña incorrectos. La contraseña se ve con asteriscos:

![Inicio de sesión incorrecto](capturas/06_login_incorrecto.png)

**Respuesta correcta (registro):** la interfaz pasa a GUARDADO con el mensaje en verde:

![Registro correcto](capturas/07_registro_correcto.png)

**Respuesta `409`:** al intentar registrar un nombre que ya existe:

![Usuario repetido](capturas/10_usuario_repetido.png)

**Respuesta correcta (login):** el resumen muestra la partida que ya estaba guardada en el servidor:

![Inicio de sesión correcto](capturas/11_login_correcto.png)

### 7.4 Abrir la página GUARDADO: `GET /api/partidas`

Al entrar se muestra "Buscando tu partida en el servidor...". Después, en `MainMenu.OnLatestSave`:

- **Hay partida:** se muestra el resumen, `daniel:  MUNDO 2 · 3150 PUNTOS · 24 MONEDAS · 3 VIDAS`,
  y se guarda su `id` para que la siguiente vez se sobrescriba con `PUT`.
- **Lista vacía:** se muestra "Todavía no tienes ninguna partida guardada" (captura de registro correcto, apartado 7.3).
- **Error:** se muestra en rojo. Si era `401`, se vuelve a la página de inicio de sesión (apartado 8.3).

### 7.5 Guardar partida: `PUT /api/partidas/{id}` o `POST /api/partidas`

`MainMenu.SaveGame`. Si ya hay partida, la sobrescribe. Si no hay o el servidor responde `404`, crea una nueva.

- **Correcto:** el resumen se actualiza con la partida guardada, aparece "Partida guardada en el
  servidor" y se guarda también una copia local en `partida.json`.
- **`409`:** aparece "Solo puedes tener 3 partidas guardadas.".

![Partida guardada en el servidor](capturas/08_partida_guardada.png)

### 7.6 Cargar partida: `GET /api/partidas`

`MainMenu.OnLoadRequested`: si hay partida, el menú se cierra y el juego empieza en ese mundo con
esos puntos, monedas y vidas (`Game.ContinueFrom`). Si no hay, aparece "No tienes ninguna partida guardada".

Partida cargada. Con la sesión iniciada, el HUD muestra el nombre del usuario arriba a la derecha:

![Partida cargada desde el servidor](capturas/12_partida_cargada.png)

### 7.7 Ranking: `GET /api/puntuaciones?top=10`

Al entrar se muestra "Cargando el ranking...". Después, en `MainMenu.OnRanking`:

- Se crea una línea por jugador: `1. daniel   12400 PUNTOS   (MUNDO 4)`. El primero aparece en **dorado**.
- Si no hay puntuaciones: "Todavía no hay puntuaciones".
- Si el servidor está apagado: el mensaje de conexión en rojo.

![Ranking](capturas/14_ranking.png)

Con el servidor apagado, la petición no puede conectar y aparece el aviso para arrancarlo. En la
captura (de la primera versión) el aviso se dibujaba encima del texto de ayuda de abajo; ya está
corregido y ahora aparece en el hueco de la lista, que está vacía.

![Ranking con el servidor apagado](capturas/18_servidor_apagado.png)

### 7.8 Fin de partida: `POST /api/puntuaciones`

`Game.SubmitScore`, al perder todas las vidas o al ganar el último mundo. El texto aparece en la
pantalla final, debajo del mensaje principal:

| Situación | Texto |
|---|---|
| Modo administrador (no se hace la petición) | "Modo administrador: la puntuación no va al ranking" (apartado 8.4) |
| Sin sesión (no se hace la petición) | "Inicia sesión en GUARDADO para salir en el ranking" |
| Mientras se envía | "Enviando puntuación al ranking..." |
| Correcto | "¡Puesto *N* en el ranking!", con la posición que devuelve el servidor |
| Error | El mensaje de error |

![Game over con la posición en el ranking](capturas/13_game_over_ranking.png)

### 7.9 Cerrar sesión (no hace petición)

`ApiClient.Logout()` borra el token, se vuelve a la página de cuenta y aparece "Sesión cerrada".
El nombre de usuario desaparece del HUD. El campo de contraseña queda vacío:

![Sesión cerrada](capturas/09_sesion_cerrada.png)

---

## 8. Seguridad en el cliente: sesión, servicios protegidos y administrador

### 8.1 Cómo funciona la sesión

La sesión usa el **JWT** que crea el servidor (apartado 4.2):

1. El jugador escribe usuario y contraseña en la página **CUENTA**.
2. `ApiClient.Login` / `Register` envía `POST /api/auth/login` o `/api/auth/registro` con
   `{ "nombreUsuario", "contrasena" }`.
3. El servidor devuelve `{ "token", "nombreUsuario", "expira" }`.
4. `ApiClient` guarda `Token` y `UserName`. `ApiClient.LoggedIn` indica si hay sesión.
5. Todas las peticiones siguientes llevan la cabecera `Authorization: Bearer <token>`.
6. La sesión termina al cerrar sesión, al cerrar el juego o cuando el servidor rechaza el token.

### 8.2 Medidas en el cliente (Unity)

| Medida | Dónde | Por qué |
|---|---|---|
| El token solo se guarda **en memoria**, nunca en `PlayerPrefs` ni en archivos | `ApiClient.Token` (propiedad con `private set`) | Nadie puede leerlo del disco. Al cerrar el juego, la sesión se cierra |
| Solo `ApiClient` puede cambiar el token | `private set` en `Token` y `UserName` | El resto del juego solo puede leerlo o cerrar sesión con `Logout()` |
| La cabecera `Authorization: Bearer` se añade en un único sitio | `ApiClient.Send` | Todas las llamadas protegidas se autentican igual |
| Al recibir `401` se cierra la sesión sola | `ApiClient.Send` (`if (responseCode == 401 && LoggedIn) Logout()`) | Si el token caduca o no es válido, no se sigue usando |
| La interfaz vuelve a la página de inicio de sesión cuando la sesión caduca | `MainMenu.ShowServerError` | El jugador ve que tiene que volver a entrar |
| Campo de contraseña oculto | `GUI.PasswordField(..., '*', 64, ...)` en `MainMenu.DrawLoginFields` | La contraseña no se ve en pantalla |
| La contraseña se borra de memoria después de iniciar sesión | `passwordField = ""` en `MainMenu.OnLoggedIn` | No se queda guardada en el menú |
| Límites de longitud iguales a los del servidor (20 y 64 caracteres) | `GUI.TextField(..., 20)` y `GUI.PasswordField(..., 64)` | No se pueden escribir datos que el servidor rechazaría |
| La puntuación solo se envía con sesión iniciada | `Game.SubmitScore` (`if (!ApiClient.LoggedIn)`) | No se hacen peticiones protegidas sin token |
| GUARDADO pide iniciar sesión antes de entrar | `MainMenu.Choose` (`ApiClient.LoggedIn ? Page.Save : Page.Account`) | Las partidas son privadas de cada usuario |
| Tiempo máximo de espera de 5 segundos | `UnityWebRequest { timeout = 5 }` | El juego no se queda esperando para siempre |
| Errores del servidor mostrados sin detalles técnicos | `ApiClient.ErrorMessage` | Solo se muestra el texto de `{ "mensaje" }` o el código de estado |
| No se envían peticiones mientras hay otra en curso | `MainMenu.Busy` | Evita repetir peticiones por pulsar varias veces |
| HTTP sin cifrar solo en el editor y en las builds de desarrollo | `Editor/NetworkSettings.cs` (`InsecureHttpOption.DevelopmentOnly`) | Una build final no puede usar HTTP: tendría que usar HTTPS |

### 8.3 Servicios protegidos

| Servicio | Protegido | Qué pasa sin token |
|---|:---:|---|
| `POST /api/auth/registro`, `POST /api/auth/login` | No (límite de 5 intentos por minuto e IP) | `429` si se superan los intentos |
| `GET /api/auth/yo` | 🔒 | `401` "Tienes que iniciar sesión." |
| `GET`, `POST`, `PUT`, `DELETE /api/partidas` | 🔒 | `401` |
| `GET /api/puntuaciones` | No (el ranking es público) | — |
| `POST /api/puntuaciones` | 🔒 | `401` |

Cómo se protegen en el servidor: apartados 4.2 y 4.3.

**Ejemplo completo: sesión caducada**

1. El jugador inició sesión hace más de 2 horas y entra en **GUARDADO**.
2. `GET /api/partidas` lleva un token caducado → el servidor responde `401` con
   `{ "mensaje": "Tienes que iniciar sesión." }`.
3. `ApiClient.Send` ve el `401` y llama a `Logout()`.
4. `MainMenu.ShowServerError` ve que ya no hay sesión, abre la página **CUENTA** y muestra el mensaje en rojo.
5. El jugador vuelve a iniciar sesión y recibe un token nuevo.

### 8.4 Inicio de sesión de administrador y panel

En la página **CUENTA** (GUARDADO sin sesión iniciada) se puede entrar como administrador con el
usuario `admin` y la contraseña `admin12345`. En vez de iniciar sesión en el servidor, se activa el
**modo administrador**: empieza la partida (o se reanuda la que hubiera en curso) con el panel
abierto, y el HUD muestra **ADMIN** arriba a la derecha.

![Inicio de sesión como administrador](capturas/19_cuenta_admin.png)

**Cómo funciona**

1. `MainMenu.Choose`, al pulsar INICIAR SESIÓN, pregunta primero a `AdminMode.TryLogin(usuario, contraseña)`.
2. `AdminMode` calcula el **hash SHA-256** de la contraseña escrita y lo compara con el hash guardado.
   En el código solo está el hash, nunca la contraseña.
3. Si coincide, se borra el campo de contraseña, `AdminMode.Active` pasa a `true` y se llama a
   `Game.StartAsAdmin()`, que empieza la partida y abre el panel. **No se hace ninguna petición a la API.**
4. Si no coincide, se sigue con el inicio de sesión normal en el servidor (apartado 7.3).

**El panel** (`AdminPanel.cs`) se abre y se cierra con **F1** y se usa con el ratón, así que el
teclado sigue libre para jugar. Cada botón llama a un método `Admin...` de `Game`:

| Sección | Qué hace | Método |
|---|---|---|
| Sacar power-up | Baya, guindilla o estrella, 2,5 casillas delante del jugador | `Game.AdminSpawnPowerUp` → `PowerUp.Spawn` |
| Sacar enemigo | Slime, erizo, murciélago, rana, cactus o fantasma, 4 casillas delante | `Game.AdminSpawnEnemy` |
| | Eliminar todos los enemigos | `Game.AdminDefeatEnemies` |
| Mundo | Ir a cualquiera de los 4 mundos, conservando puntos, monedas y vidas | `Game.AdminGoToWorld` |
| Puntos | −1000, −100, +100, +1000 (nunca baja de 0) | `Game.AdminChangeScore` |
| Monedas y vidas | ±10 monedas, ±1 vida (las vidas no bajan de 1) | `Game.AdminChangeCoins`, `Game.AdminChangeLives` |
| Partida | Pausar y reanudar (`Time.timeScale`), cerrar el panel, salir del modo administrador | |

![Panel de administrador](capturas/20_panel_admin.png)

Después de sacar una baya, un slime y un murciélago y sumar 1000 puntos:

![Acciones del panel](capturas/21_panel_admin_acciones.png)

**Medidas de seguridad**

| Medida | Dónde | Por qué |
|---|---|---|
| Solo se guarda el **hash SHA-256** de la contraseña | `AdminMode.PasswordHash` | La contraseña no aparece en el código fuente ni en el juego compilado |
| Las credenciales de administrador **nunca se envían al servidor** | `MainMenu.Choose` | El administrador no tiene ningún permiso en la API: solo cambia la partida en el propio ordenador |
| En modo administrador **la puntuación no va al ranking** | `Game.SubmitScore` (`if (AdminMode.Active)`) | Los puntos cambiados desde el panel no pueden colarse en el ranking online |
| El panel solo existe mientras el modo está activo, y se puede salir de él | `AdminPanel.OnGUI`, `AdminMode.Exit` | Sin el inicio de sesión especial no hay forma de abrirlo |

Al acabar la partida en modo administrador, la pantalla final avisa de que la puntuación no se envía:

![Fin de partida en modo administrador](capturas/22_admin_game_over.png)

**Límites:** como todo ocurre en el cliente, esta comprobación sirve para un panel de pruebas, no
para proteger datos. Si hiciera falta un administrador con permisos en el servidor (por ejemplo,
para borrar puntuaciones), habría que crear un rol `Admin` en la API y comprobarlo con
`[Authorize(Roles = "Admin")]` (apartado 4.3). Por otro lado, la página CUENTA solo aparece sin
sesión iniciada, así que para entrar como administrador hay que cerrar antes la sesión normal.
Las capturas 20 a 22 se hicieron antes de corregir la línea del HUD, por eso sale cortada.

---

# Parte 3. Ejecución

## 9. Cómo crear y ejecutar el .exe

### 9.1 Qué se genera

La versión para jugar sin Unity se crea en la carpeta `Build/Juegardo/`:

```
Build/Juegardo/
├── Jugar.bat          Arranca el servidor y el juego, y cierra el servidor al salir (es el que hay que abrir)
├── Juegardo.exe       El juego
├── Juegardo_Data/, MonoBleedingEdge/, UnityPlayer.dll...   Archivos que necesita el juego
└── Servidor/
    └── JuegardoApi.exe   El servidor, con .NET incluido
```

`Juegardo.exe` y `Jugar.bat` los genera `BuildGame.cs` (apartado 9.2). `Servidor/` se genera
con `dotnet publish` (apartado 9.3).

No hace falta tener instalado **ni Unity ni .NET**. Para llevarlo a otro ordenador basta con
copiar la carpeta `Build/Juegardo` entera (o comprimirla en un ZIP).

La carpeta `Build/` está en el `.gitignore`, así que no se sube al repositorio. Para compartir el
juego hay que pasar el ZIP o subirlo como *Release* en GitHub.

### 9.2 Compilar el juego (Unity)

Se usa el sistema de compilación del framework, `BuildPipeline.BuildPlayer`, desde el script de
editor `Assets/Scripts/Editor/BuildGame.cs`. Hay dos formas de lanzarlo:

- **Desde el editor:** menú **Juegardo → Crear .exe para Windows**. Al terminar se abre la carpeta.
- **Desde la línea de comandos**, con el proyecto cerrado en el editor:

  ```bat
  "C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe" -batchmode -quit ^
    -projectPath C:\ruta\al\proyecto -executeMethod BuildGame.Windows -logFile build.log
  ```

El script compila las escenas activas en **File → Build Profiles** para Windows de 64 bits y deja
el resultado en `Build/Juegardo/Juegardo.exe`. Después escribe el lanzador `Jugar.bat` al lado y
borra la carpeta `Juegardo_BackUpThisFolder_ButDontShipItWithYourGame`, que son archivos de
depuración de IL2CPP que no hacen falta para jugar.

Es una **Development Build** a propósito: el juego habla con el servidor por
`http://localhost:5080`, y el proyecto solo permite HTTP sin cifrar en las builds de desarrollo
(`NetworkSettings.cs`, apartado 8.2). Por eso aparece el texto "Development Build" en una esquina.
Para una versión final habría que servir la API por HTTPS y quitar esa opción.

### 9.3 Compilar el servidor (ASP.NET Core)

Desde la carpeta `Servidor/`:

```bash
dotnet publish JuegardoApi.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ../Build/Juegardo/Servidor
```

- `--self-contained true` incluye .NET dentro del `.exe`, así que el ordenador no necesita tenerlo instalado.
- `-p:PublishSingleFile=true` junta el servidor en un solo `JuegardoApi.exe`.
- Si no tienes .NET instalado, puedes usar el que trae Unity:
  `C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Data\DotNetSdk\dotnet.exe`.

### 9.4 Ejecutarlo

Doble clic en **`Jugar.bat`**. Lo que hace es:

1. Configurar el servidor para uso local (`ASPNETCORE_ENVIRONMENT=Development`, que usa la clave
   JWT de `appsettings.Development.json`, y `ASPNETCORE_URLS=http://localhost:5080`).
2. Arrancar `Servidor/JuegardoApi.exe` en una ventana minimizada. La primera vez crea la base de
   datos `juegardo.db`, vacía, y aplica las migraciones.
3. Esperar 3 segundos y abrir `Juegardo.exe` desde un pequeño proceso de PowerShell oculto.
4. Cuando el juego se cierra (con **SALIR**, Alt+F4 o la X de la ventana), ese proceso **apaga el
   servidor**. Solo apaga el de su propia carpeta: si hay otra copia del juego con su servidor, no la toca.

Si se abre `Juegardo.exe` directamente, el juego funciona, pero GUARDADO y RANKING dirán que no se
puede conectar con el servidor. El inicio de sesión de administrador (apartado 8.4) sí funciona sin
servidor.

**Datos que no van en la carpeta:**

- **Cuentas, partidas y ranking:** están en `Servidor/juegardo.db`, en el ordenador donde se juega.
  En otro ordenador empiezan vacíos.
- **Copia local de la partida:** está en `partida.json`, dentro de
  `C:\Users\<usuario>\AppData\LocalLow\DefaultCompany\Juegardo\`.

---

## Cómo probarlo

**Con el .exe:** doble clic en `Build/Juegardo/Jugar.bat` (apartado 9).

**Desde Unity:**

1. Arrancar el servidor con `Servidor/iniciar-servidor.bat` (escucha en `http://localhost:5080`).
2. Abrir el proyecto en Unity Hub y pulsar **Play**.

**En el menú del juego:**

- **GUARDADO**: registrarse o iniciar sesión, guardar y cargar partida.
- **RANKING**: ver las puntuaciones.
- **SALIR**: cerrar el juego (con `Jugar.bat`, el servidor se cierra también).
- **Administrador**: en GUARDADO, iniciar sesión con `admin` / `admin12345`. **F1** abre y cierra el panel.
- Para ver los mensajes de error, probar con una contraseña incorrecta, con un usuario repetido
  o con el servidor apagado.

**Controles:** flechas o A/D para moverse, Espacio, W o flecha arriba para saltar (más alto si se
mantiene), X, J o Mayúsculas para lanzar fuego, ESC para volver al menú.

**Solo la API**, con el servidor arrancado:

```bash
curl -X POST http://localhost:5080/api/auth/registro -H "Content-Type: application/json" \
  -d '{"nombreUsuario":"prueba","contrasena":"secreta123"}'
curl http://localhost:5080/api/partidas -H "Authorization: Bearer <token>"
curl "http://localhost:5080/api/puntuaciones?top=10"
```
