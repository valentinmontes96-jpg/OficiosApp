# Guía de Estudio y Defensa Técnica — OficiosApp

> Documento pensado para repasar toda la arquitectura, decisiones de diseño, flujo de datos y preguntas frecuentes de defensa oral sobre la solución **OficiosApp**.

---

## 1. Resumen Ejecutivo (Cómo presentar el proyecto en 2 minutos)

**OficiosApp** es una plataforma multiplataforma (Backend REST API + Portal Web Administrativo + Aplicación Móvil/Escritorio híbrida) que conecta **clientes** que necesitan resolver trabajos de oficios (plomería, electricidad, gasista, carpintería, etc., incluyendo **urgencias**) con **profesionales** que ofrecen esos servicios filtrados por rubro, zona geográfica y disponibilidad horaria.

### Roles del sistema
El sistema maneja **3 roles** almacenados en la tabla `Roles` e incluidos como claim `IdRol` dentro del token JWT:

| `IdRol` | Rol | Canal principal | Responsabilidades |
| :---: | :--- | :--- | :--- |
| **1** | **Admin** | Web (`/admin`) | Supervisión de métricas, auditoría y gestión de usuarios/roles, alta/baja lógica de categorías de oficios y zonas de cobertura. |
| **2** | **Cliente** | Mobile (`/home-cliente`) y Web (`/explorar`) | Explorar categorías, buscar profesionales por rubro/urgencia, consultar perfiles/horarios/reseñas y crear/seguir solicitudes de citas. |
| **3** | **Profesional** | Mobile (`/home-profesional`) | Configurar perfil comercial (biografía, tarifa base, disponibilidad de urgencia), asignar categorías, zonas y horarios de atención, y aceptar/completar/cancelar citas. |

### Stack tecnológico principal
- **Framework y lenguaje:** .NET 10 / C# (con `Nullable` e `ImplicitUsings` habilitados).
- **Backend:** ASP.NET Core Web API (`OficiosApp.API`), Swagger / OpenAPI (`Swashbuckle.AspNetCore`), **Serilog** (logs estructurados en consola y archivo), autenticación **JWT Bearer** y hashing de contraseñas con **BCrypt**.
- **Persistencia:** **Entity Framework Core 10** sobre **MySQL** (`MySql.EntityFrameworkCore` / `MySqlConnector`).
- **Frontend Web:** **Blazor Server** (`InteractiveServerRenderMode`) + **MudBlazor 9**.
- **Frontend Mobile / Desktop:** **.NET MAUI Blazor Hybrid** (compila nativo para **Android**, **Windows**, iOS y macOS compartiendo vistas Razor).
- **Despliegue de API:** Publicada en `https://oficiosapi.runasp.net/` (MonsterASP), consumida por Web y Mobile vía `HttpClient`.

---

## 2. Arquitectura General y Regla de Dependencias

La solución (`OficiosApp.slnx`) está dividida en **7 proyectos** siguiendo los principios de **Arquitectura Limpia (Clean Architecture) / Arquitectura en Capas Desacoplada** y **Separación de Responsabilidades (SoC)**.

```mermaid
flowchart TD
    subgraph Clientes["Capa de Presentación (Clientes)"]
        WEB["OficiosApp.Web\n(Blazor Server + MudBlazor)"]
        MOB["OficiosApp.Mobile\n(.NET MAUI Blazor Hybrid)"]
    end

    subgraph SharedLayer["Contratos Compartidos"]
        SHR["OficiosApp.Shared\n(DTOs + BaseResponse)"]
    end

    subgraph Backend["Backend REST"]
        API["OficiosApp.API\n(Controllers, Program.cs,\nMiddleware, DataSeeder)"]
        APP["OficiosApp.Application\n(Servicios de Negocio,\nInterfaces, JWT, BCrypt)"]
        INF["OficiosApp.Infrastructure\n(EF Core DbContext, MySQL,\nUnitOfWork, Repositories)"]
        DOM["OficiosApp.Domain\n(18 Entidades,\nIUnitOfWork, IGenericRepository)"]
    end

    DB[("Base de Datos\nMySQL")]

    WEB -- "HTTPS + JWT (JSON)" --> API
    MOB -- "HTTPS + JWT (JSON)" --> API

    WEB --> SHR
    MOB --> SHR

    API --> APP
    API --> INF
    API --> SHR

    APP --> DOM
    APP --> SHR

    INF --> DOM
    DOM --> SHR

    INF -- "Entity Framework Core" --> DB
```

### ¿Por qué se organizó así? (Argumento clave para la defensa)
1. **Desacoplamiento de la base de datos (Inversión de Dependencias - DIP):** `OficiosApp.Application` **no referencia** a `OficiosApp.Infrastructure` ni a `Entity Framework Core`. Solo conoce las interfaces `IUnitOfWork` e `IGenericRepository<T>` definidas en `OficiosApp.Domain`. Si mañana cambiáramos MySQL por PostgreSQL o SQL Server, el código de negocio en `Application` no se toca.
2. **Contratos únicos (`OficiosApp.Shared`):** Los DTOs de entrada/salida y `BaseResponse<T>` se escriben una sola vez y los referencian tanto la API como Web y Mobile. Eso garantiza tipado fuerte de punta a punta y evita inconsistencias al serializar/deserializar JSON.
3. **Múltiples clientes contra una sola API:** Tanto Blazor Web como MAUI Mobile consumen los mismos endpoints REST, evitando duplicar reglas de negocio en los frontends.

---

## 3. Anatomía de la Solución: los 7 Proyectos en Detalle

### 3.1 `OficiosApp.Domain` — El núcleo del negocio
Contiene el modelo conceptual del sistema y los contratos de acceso a datos, sin depender de ningún framework web ni motor de base de datos.

- **`Entities/` (18 entidades):**
  - *Identidad y Perfiles:* `Rol`, `Usuario`, `Cliente`, `Profesional`.
  - *Clasificación y Geografía:* `Categoria`, `Provincia`, `Zona` (ciudad/localidad asociada a una provincia), `ProfesionalCategoria`, `ProfesionalZona`.
  - *Disponibilidad y Portfolio:* `HorarioAtencion`, `FotoPortfolio`.
  - *Transacciones y Trazabilidad:* `EstadoCita`, `Cita`, `HistorialEstadoCita`.
  - *Valoraciones y Preferencias:* `Resena` (en archivo `Reseña.cs`), `Favorito`.
  - *Operación y Moderación:* `Notificacion`, `ReporteUsuario`.
- **`Interfaces/`:**
  - `IGenericRepository<T>`: define las 6 operaciones CRUD base (`ObtenerPorIdAsync`, `ObtenerTodosAsync`, `BuscarAsync`, `AgregarAsync`, `Actualizar`, `Eliminar`).
  - `IUnitOfWork`: agrupa todos los repositorios de entidades y expone `GuardarCambiosAsync()` (heredando de `IDisposable`).

---

### 3.2 `OficiosApp.Infrastructure` — Persistencia con EF Core + MySQL
Es la única capa que sabe que los datos se guardan en MySQL usando Entity Framework Core.

- **`Data/ApplicationDbContext.cs`:**
  - Declara los `DbSet<T>` de las 18 entidades (incluyendo `Provincias`).
  - En `OnModelCreating` configura con **Fluent API** las reglas relacionales que no alcanzan con Data Annotations (claves compuestas, relaciones 1:1, relación `Provincia (1) → (N) Zona`, índice único compuesto `(IdProvincia, Nombre)`, políticas de borrado `Cascade`/`Restrict`/`SetNull`, índice único en `Email` y precisión decimal).
- **`Repositories/GenericRepository.cs`:**
  - Implementa `IGenericRepository<T>` usando `_context.Set<T>()`. Permite consultar por predicado LINQ (`Expression<Func<T, bool>>`) sin exponer `DbContext` a la capa de aplicación.
- **`Repositories/UnitOfWork.cs`:**
  - Instancia todos los `GenericRepository<T>` (incluido `Provincias`) compartiendo **una misma instancia** de `ApplicationDbContext`.
  - Su método `GuardarCambiosAsync()` llama a `_context.SaveChangesAsync()`, garantizando que múltiples operaciones (por ejemplo, actualizar el estado de una `Cita` y registrar una fila en `HistorialEstadoCita`) se confirmen juntas de forma atómica.
- **`DependencyInjection.cs`:**
  - Método de extensión `AddInfrastructureServices()` que registra `IUnitOfWork` y `IGenericRepository<>` con ciclo de vida **`Scoped`** (una instancia por petición HTTP).

---

### 3.3 `OficiosApp.Application` — Lógica de negocio y casos de uso
Orquesta las reglas del dominio usando `IUnitOfWork` y traduce entre entidades de `Domain` y DTOs de `Shared`.

- **`Interfaces/` y `Services/` (16 servicios):**
  - `AuthService` + `TokenService`: registro (verifica email duplicado, hashea contraseña con `BCrypt.Net.BCrypt.HashPassword`), login (verifica hash con `BCrypt.Verify` y valida `usuario.Activo`), y emisión de JWT firmado con **HMAC-SHA256** (`HmacSha256`) conteniendo los claims `NameIdentifier`, `Email`, `Name` e `IdRol`.
  - `CitaService`: crea citas en estado inicial `1` (*Pendiente*), registra automáticamente el primer registro en `HistorialEstadoCita`, y cada vez que cambia de estado (`CambiarEstadoAsync`) actualiza `FechaRespuesta` y agrega un nuevo registro de auditoría indicando qué usuario realizó la acción y con qué observación.
  - `ProfesionalService`: crea/actualiza la extensión `Profesional` del usuario (`DisponibleUrgencia`, `TarifaBase`, `Biografia`) y gestiona las tablas intermedias `ProfesionalesCategorias` y `ProfesionalesZonas` (limpiando y reasignando las listas).
  - `ZonaService`: gestiona las provincias (`ObtenerProvinciasAsync`) y las ciudades (`Zona`) filtrables por provincia, validando que no haya ciudades duplicadas dentro de una misma provincia.
  - `UsuarioService`: gestiona perfil propio (`mi-perfil`) y administración de usuarios, incluyendo el mapeo de `IdRol` y nombre del `Rol`.
  - Resto de servicios de dominio: `CategoriaService`, `ClienteService`, `EstadoCitaService`, `FavoritoService`, `FotoPortfolioService`, `HorarioAtencionService`, `NotificacionService`, `ReporteUsuarioService`, `ResenaService`, `RolService`.
- **`DependencyInjection.cs`:**
  - Método de extensión `AddApplicationServices()` que registra los servicios de negocio como **`Scoped`**.

---

### 3.4 `OficiosApp.Shared` — Contratos y envoltorios compartidos
Proyecto de biblioteca de clases ligero, referenciado por el backend y ambos frontends.

- **`Dtos/Base/BaseResponse.cs`:**
  - Envoltorio estándar `{ Success, ErrorMessage, Data }` devuelto por los servicios y endpoints para que los clientes puedan evaluar éxito o error de negocio de forma uniforme.
- **`Dtos/` organizados por dominio:** `Auth`, `Categoria`, `Citas`, `Clientes`, `Favoritos`, `FotoPortfolio`, `HorarioAtencion`, `Notificaciones`, `Perfil`, `Profesional`, `Reportes`, `Resenas`, `Roles`, `Usuarios`, `Zonas` (incluye `ProvinciaResponseDto`, `ZonaResponseDto` con `NombreCompleto` y `CatalogoArgentina` con las 24 provincias y 60 localidades de La Pampa).
- **¿Por qué usar DTOs y no las entidades de `Domain`?**
  - **Seguridad:** evita filtrar campos sensibles como `PasswordHash` hacia el cliente y previene ataques de *over-posting* (que un usuario envíe campos que no debería modificar, como `IdRol` en un endpoint de perfil común).
  - **Desacoplamiento:** permite cambiar el esquema de la base de datos sin romper los contratos JSON de Mobile o Web.

---

### 3.5 `OficiosApp.API` — Puerta de entrada HTTP REST
Expone los casos de uso mediante HTTP/JSON y centraliza infraestructura transversal (seguridad, logs, errores, documentación Swagger y sembrado inicial).

- **`Program.cs` (Configuración y Pipeline HTTP):**
  1. **Serilog:** configurado con *bootstrap logger* al arranque y `UseSerilogRequestLogging()` para auditar cada request HTTP en consola y archivos en `Logs/`.
  2. **Configuración por entornos y secretos:** combina `appsettings.json` (público en Git) con `appsettings.Development.json` + `User Secrets` en local y `appsettings.Production.json` en MonsterASP (todos excluidos en `.gitignore` para nunca exponer contraseñas ni `Jwt:Key` en GitHub).
  3. **DbContext + DI:** registra `ApplicationDbContext` con MySQL y llama a `AddApplicationServices()` + `AddInfrastructureServices()`.
  4. **CORS (`PermitirTodo`):** habilita peticiones desde Blazor Web y MAUI Mobile.
  5. **JWT Bearer (`AddAuthentication` + `AddJwtBearer`):** valida firma simétrica (`ValidateIssuerSigningKey = true`) y expiración (`ValidateLifetime = true`).
  6. **Swagger con seguridad Bearer:** permite probar endpoints autenticados ingresando el token desde la interfaz web de desarrollo.
  7. **Orden crítico de Middlewares:**
     `UseSerilogRequestLogging` → `ExceptionMiddleware` → `Swagger (Dev)` → `UseCors` → `UseHttpsRedirection` → **`UseAuthentication`** → **`UseAuthorization`** → `MapControllers`.
     *(Nota de defensa: `UseAuthentication` siempre debe ir antes de `UseAuthorization`, porque primero hay que identificar quién es el usuario a partir del JWT y luego verificar si tiene permiso).*
  8. **Data Seeding al inicio (`DataSeeder.SeedAsync`):** ejecuta dentro de un `IServiceScope` al arrancar la app para sembrar de forma idempotente roles, 4 estados de cita, 7 categorías base, las **24 provincias de Argentina**, **60 localidades de La Pampa** y el usuario Admin si existen `AdminSeed:Email` y `AdminSeed:Password` en configuración.
- **`Middlewares/ExceptionMiddleware.cs`:**
  - Captura cualquier excepción no controlada en todo el pipeline, la loguea con Serilog y responde con código `500` en formato estándar **RFC 7807 (`ProblemDetails`, `application/problem+json`)**.
  - En **Desarrollo** expone `exception.Message` para depurar; en **Producción** devuelve un mensaje genérico seguro para no filtrar detalles internos de la BD o stack traces.
- **`Controllers/` (15 controladores):** delegan la lógica a los servicios de `Application` y extraen el `IdUsuario` del usuario logueado directamente desde los claims del JWT (`ClaimTypes.NameIdentifier`), nunca confiando en un ID enviado en el body para acciones personales (`mi-perfil`, `mis-citas`, `mis-zonas`, etc.).

---

### 3.6 `OficiosApp.Web` — Portal Web y Panel Administrativo
Aplicación **Blazor Server** (`InteractiveServerRenderMode`) con interfaz **MudBlazor**.

- **¿Cómo funciona Blazor Server?**
  - Los componentes `.razor` se ejecutan en el servidor y las actualizaciones del DOM / eventos del usuario viajan en tiempo real por una conexión **SignalR (WebSockets)**.
- **Autenticación y sesión en Web (`Services/`):**
  - `CustomAuthStateProvider` (hereda de `AuthenticationStateProvider`): guarda y lee el JWT cifrado en el navegador usando **`ProtectedLocalStorage`**, lo cachea en memoria por circuito, decodifica el payload **Base64Url (RFC 7515)** convirtiendo `-` y `_` antes de deserializar, normaliza los claims de rol (`IdRol`, `role`, `ClaimTypes.Role`) y notifica cambios a `<AuthorizeView>`.
  - `CustomAuthHandler`: esquema neutro (`CustomScheme`) necesario para que el middleware de ASP.NET Core no interfiera con la autenticación gestionada vía SignalR por Blazor Server.
  - `AuthService`, `UsuarioService`, `CategoriaService`, `ZonaService`, `ProfesionalesService`: servicios HTTP `Scoped` que consumen la API adjuntando el header `Authorization: Bearer <token>`.
  - **Gestión de Ciudades (`GestionZonas.razor`):** muestra las ciudades agrupadas por provincia, filtro por provincia y texto, y selector de provincia en el modal de alta/edición con validación de duplicados.
- **Control de acceso en vistas:**
  - Las páginas administrativas (`/admin`, `/admin/usuarios`, `/admin/categorias`, `/admin/zonas`) usan `@attribute [Authorize]` y verifican dentro de `<AuthorizeView>` que el claim `IdRol == "1"`; de lo contrario redirigen a `/explorar`.

---

### 3.7 `OficiosApp.Mobile` — App Multiplataforma Cliente y Profesional
Aplicación **.NET MAUI Blazor Hybrid**: corre de forma nativa en **Android** y **Windows** alojando componentes Blazor dentro de un `BlazorWebView` sin depender de un servidor web remoto para renderizar la UI (solo llama a la API para los datos).

- **Infraestructura en `MauiProgram.cs`:**
  - Registra `AddMauiBlazorWebView()`.
  - Registra `ITokenStorage` (`TokenStorage`) e `IUbicacionService` (`UbicacionService`, que persiste la ciudad elegida por el cliente con `Preferences.Default`) como **`Singleton`**.
  - Registra `MobileAuthHeaderHandler` (hereda de `DelegatingHandler`) como **`Transient`** y lo engancha al `HttpClient("OficiosApi")` con `.AddHttpMessageHandler<MobileAuthHeaderHandler>()`.
  - **¿Qué hace `MobileAuthHeaderHandler`?** Intercepta automáticamente **cada petición HTTP saliente**, lee el JWT desde `ITokenStorage` e inyecta el header `Authorization: Bearer <token>` sin repetir ese código en cada servicio.
- **Almacenamiento seguro multiplataforma (`TokenService.cs`):**
  - En Android usa `SecureStorage.Default` (almacenamiento encriptado del sistema operativo).
  - En Windows Unpackaged (`<WindowsPackageType>None</WindowsPackageType>` + `<WindowsAppSDKSelfContained>true</WindowsAppSDKSelfContained>` en `.csproj`), donde `SecureStorage` no está disponible sin empaquetado MSIX, cae automáticamente a un archivo local en `LocalApplicationData`, permitiendo ejecutar la misma app tanto en **Emulador Android** como en **Windows Machine**.
- **Separación de experiencia por rol y cobertura Provincia → Ciudad:**
  - Se eliminó un Home genérico único y se separaron responsabilidades en dos ecosistemas distintos:
    - **Flujo Cliente (`/home-cliente`):** componente reutilizable `SelectorCiudad.razor` (agrupado por provincia y persistido en `UbicacionService`), grilla visual de categorías con contador filtrado por ciudad, urgencias (`/urgencias`), resultados (`/resultados/{IdCategoria}`), detalle completo de profesional (`/profesional/{IdProfesional}`) y seguimiento de citas (`/solicitudes` / `/citas`).
    - **Flujo Profesional (`/home-profesional`):** bandeja de solicitudes recibidas (`/solicitudes-profesional`), perfil comercial y switch de urgencia (`/perfil-profesional`), asignación de rubros (`/mis-categorias`), **Mis Ciudades de Cobertura (`/mis-zonas`)** con selector de provincia (La Pampa por defecto), buscador, chips multi-provincia y botón `+ Toda la provincia`, y agenda semanal (`/mis-horarios`).
  - `MainLayout.razor` adapta dinámicamente la barra de navegación inferior según el rol autenticado.

---

## 4. Modelo de Datos y Decisiones Relacionales

```mermaid
erDiagram
    ROL ||--o{ USUARIO : "tiene"
    USUARIO ||--o| CLIENTE : "extiende 1:1"
    USUARIO ||--o| PROFESIONAL : "extiende 1:1"
    USUARIO ||--o{ NOTIFICACION : "recibe"
    USUARIO ||--o{ REPORTE_USUARIO : "denuncia / es denunciado / resuelve"

    PROFESIONAL ||--o{ PROFESIONAL_CATEGORIA : "ofrece"
    CATEGORIA ||--o{ PROFESIONAL_CATEGORIA : "agrupa"

    PROFESIONAL ||--o{ PROFESIONAL_ZONA : "cubre"
    ZONA ||--o{ PROFESIONAL_ZONA : "incluye"
    PROVINCIA ||--o{ ZONA : "agrupa ciudades"

    PROFESIONAL ||--o{ HORARIO_ATENCION : "define"
    PROFESIONAL ||--o{ FOTO_PORTFOLIO : "publica"

    CLIENTE ||--o{ FAVORITO : "guarda"
    PROFESIONAL ||--o{ FAVORITO : "es guardado"

    CLIENTE ||--o{ CITA : "solicita"
    PROFESIONAL ||--o{ CITA : "atiende"
    ESTADO_CITA ||--o{ CITA : "clasifica"

    CITA ||--o| RESENA : "recibe 1:1"
    CITA ||--o{ HISTORIAL_ESTADO_CITA : "audita"
    ESTADO_CITA ||--o{ HISTORIAL_ESTADO_CITA : "registra"
    USUARIO ||--o{ HISTORIAL_ESTADO_CITA : "ejecuta accion"
```

### Decisiones clave de modelado (muy preguntadas en defensas)
1. **Patrón de extensión 1:1 (PK = FK):** `Cliente` y `Profesional` usan `IdUsuario` como **clave primaria y foránea al mismo tiempo** apuntando a `Usuario`. ¿Por qué? Evita tener una tabla `Usuarios` gigante llena de valores `NULL` (como `TarifaBase` o `DisponibleUrgencia` en clientes o admins) y permite que un mismo usuario escale o extienda su perfil sin duplicar credenciales.
2. **Claves primarias compuestas en tablas puente N:M:**
   - `ProfesionalCategoria (IdUsuarioProfesional, IdCategoria)`
   - `ProfesionalZona (IdUsuarioProfesional, IdZona)`
   - `Favorito (IdUsuarioCliente, IdUsuarioProfesional)`
   Garantizan integridad a nivel de base de datos: un profesional no puede tener dos veces la misma categoría ni un cliente marcar dos veces al mismo favorito.
3. **Políticas de borrado (`DeleteBehavior`) bien pensadas:**
   - **`Cascade`:** si se elimina un `Usuario`, se eliminan sus extensiones 1:1 (`Cliente`/`Profesional`); si se elimina una `Cita`, se elimina su `Resena`.
   - **`Restrict`:** en `Cita`, `HistorialEstadoCita`, `Favorito` y `ReporteUsuario` (denunciante/denunciado) se bloquea el borrado en cascada para **evitar ciclos de cascada** en el motor SQL y no perder historial comercial/auditoría.
   - **`SetNull`:** en `ReporteUsuario.IdAdministradorResolutor`, si el admin que resolvió un reporte dejara de existir, el reporte no se borra, solo queda en `NULL` esa referencia.
4. **Trazabilidad mediante `HistorialEstadoCita`:** además de guardar el `IdEstadoCita` actual en `Cita` (para consultas rápidas), cada transición queda registrada con fecha, usuario que accionó y observaciones.
5. **Integridad y precisión:** índice `UNIQUE` en `Usuario.Email` (evita cuentas duplicadas incluso ante concurrencia) y `HasPrecision(10, 2)` en `Profesional.TarifaBase` (evita errores de redondeo de punto flotante usando `decimal`).
6. **Baja lógica (`Activo` / `Activa`):** en `Usuario`, `Categoria` y `Zona` se manejan flags booleanos para deshabilitar registros sin romper referencias históricas en citas previas.

---

## 5. Patrones de Diseño y Fundamentos Técnicos Aplicados

| Patrón / Principio | Dónde está en el código | Para qué sirve (explicación breve para defensa) |
| :--- | :--- | :--- |
| **Clean Architecture / Capas** | `Domain` ← `Application` / `Infrastructure` ← `API` | Aísla las reglas de negocio de detalles técnicos como EF Core, MySQL o ASP.NET Core. |
| **Repository Pattern** | `IGenericRepository<T>` / `GenericRepository<T>` | Abstrae las consultas EF Core detrás de una interfaz genérica y reutilizable. |
| **Unit of Work** | `IUnitOfWork` / `UnitOfWork` | Coordina múltiples repositorios bajo un único `DbContext` y confirma todos los cambios en una transacción (`GuardarCambiosAsync`). |
| **Dependency Injection (DI)** | `Program.cs`, `MauiProgram.cs`, `DependencyInjection.cs` | Invierte el control de creación de objetos, reduce acoplamiento y facilita testing y mantenimiento. |
| **DTO & Response Wrapper** | `OficiosApp.Shared/Dtos/*` y `BaseResponse<T>` | Protege las entidades del dominio, estandariza las respuestas JSON y comparte contratos entre API, Web y Mobile. |
| **Middleware (Chain of Responsibility)** | `ExceptionMiddleware` + pipeline en `Program.cs` | Centraliza el manejo de errores no controlados devolviendo `ProblemDetails` (RFC 7807) sin llenar los controllers de `try/catch`. |
| **DelegatingHandler (Interceptor HTTP)** | `MobileAuthHeaderHandler` (y `AuthHeaderHandler`) | Intercepta requests HTTP salientes para inyectar automáticamente el `Bearer token` JWT. |
| **Autenticación Stateless con JWT** | `TokenService` + `JwtBearer` + `CustomAuthStateProvider` | El servidor no guarda sesiones en memoria RAM; la identidad y rol viajan firmados en el token, permitiendo escalar horizontalmente y atender Web + Mobile por igual. |
| **Hashing seguro con Salt (BCrypt)** | `AuthService` y `DataSeeder` | Nunca se guardan contraseñas en texto plano ni con hashes rápidos inseguros (MD5/SHA256); BCrypt añade *salt* aleatorio y costo computacional contra fuerza bruta. |

### Ciclos de vida de Inyección de Dependencias usados
- **`Scoped`** (una instancia por petición HTTP en API, o por circuito SignalR en Blazor Server): `ApplicationDbContext`, `UnitOfWork`, repositorios, servicios de negocio en `Application` y servicios HTTP en `Web`/`Mobile`.
- **`Singleton`** (una sola instancia durante toda la vida de la app): `ITokenStorage` en Mobile (mantiene la sesión del dispositivo).
- **`Transient`** (nueva instancia cada vez que se solicita): `MobileAuthHeaderHandler` (estándar requerido por `IHttpClientFactory` para handlers de pipeline HTTP).

---

## 6. Flujos Clave Punta a Punta

### Flujo 1: Login, emisión de JWT y acceso por rol
```mermaid
sequenceDiagram
    actor U as Usuario (Web o Mobile)
    participant UI as Login.razor
    participant SvcCli as AuthService (Cliente)
    participant API as AuthController (API)
    participant App as AuthService + TokenService
    participant DB as MySQL (UnitOfWork)

    U->>UI: Ingresa Email y Contraseña
    UI->>SvcCli: LoginAsync(LoginRequestDto)
    SvcCli->>API: POST /api/Auth/login
    API->>App: LoginAsync(dto)
    App->>DB: Buscar Usuario por Email
    DB-->>App: Entidad Usuario (con PasswordHash y Activo)
    App->>App: BCrypt.Verify(password, hash) y verificar Activo
    App->>App: TokenService.GenerarToken(usuario) [HS256 + Claims]
    App-->>API: BaseResponse<AuthResponseDto> (incluye JWT e IdRol)
    API-->>SvcCli: 200 OK + JSON
    SvcCli->>SvcCli: Guarda JWT (ProtectedLocalStorage en Web / SecureStorage en Mobile)
    SvcCli-->>UI: Login exitoso + IdRol
    UI->>U: Redirige según rol (/admin, /home-cliente o /home-profesional)
```

### Flujo 2: Ciclo de vida de una Cita (Solicitud → Gestión → Auditoría)
```mermaid
sequenceDiagram
    actor Cli as Cliente (Mobile)
    actor Pro as Profesional (Mobile)
    participant Mob as CitaMobileService + MobileAuthHeaderHandler
    participant API as CitasController
    participant App as CitaService
    participant DB as MySQL (Citas + HistorialEstadoCita)

    Cli->>Mob: Solicita trabajo desde DetalleProfesional.razor
    Mob->>API: POST /api/Citas (Bearer JWT)
    API->>API: Extrae IdUsuarioCliente desde Claim NameIdentifier
    API->>App: CrearAsync(idCliente, dto, idEstadoInicial = 1)
    App->>DB: INSERT Cita (Estado 1: Pendiente) + INSERT HistorialEstadoCita
    DB-->>App: OK
    App-->>Cli: Cita creada (visible en /solicitudes)

    Pro->>Mob: Abre /solicitudes-profesional y pulsa "Confirmar"
    Mob->>API: PATCH /api/Citas/{id}/estado (nuevoIdEstado = 2)
    API->>App: CambiarEstadoAsync(idCita, idProfesional, 2, obs)
    App->>DB: UPDATE Cita (IdEstadoCita = 2, FechaRespuesta) + INSERT HistorialEstadoCita
    DB-->>Pro: Confirmación inmediata y auditoría guardada
```

---

## 7. Catálogo de Referencia Rápida (Endpoints y Pantallas)

### 7.1 Endpoints de `OficiosApp.API` (15 Controllers)

| Controlador | Ruta base | Endpoints principales | Acceso |
| :--- | :--- | :--- | :--- |
| `AuthController` | `api/Auth` | `POST registro`, `POST login` | Público (`[AllowAnonymous]`) |
| `UsuariosController` | `api/Usuarios` | `GET/PUT mi-perfil`, `GET`, `GET {id}`, `PUT {id}`, `DELETE {id}` | `[Authorize]` |
| `ClientesController` | `api/Clientes` | `GET {id}`, `PUT mi-perfil-cliente` | `[Authorize]` |
| `ProfesionalesController` | `api/Profesionales` | `GET`, `GET {id}` (públicos); `PUT mi-perfil-profesional`, `PUT mis-categorias`, `PUT mis-zonas` | Mixto |
| `CategoriasController` | `api/Categorias` | `GET (?soloActivas)`, `GET {id}` (públicos); `POST`, `PUT {id}`, `DELETE {id}` | Mixto |
| `ZonasController` | `api/Zonas` | `GET provincias`, `GET (?soloActivas&idProvincia)`, `GET {id}` (públicos); `POST`, `PUT {id}`, `DELETE {id}` | Mixto |
| `CitasController` | `api/Citas` | `GET`, `GET {id}`, `GET mis-citas-cliente`, `GET mis-citas-profesional`, `POST`, `PUT {id}`, `PATCH {id}/estado`, `GET {id}/historial` | `[Authorize]` |
| `EstadosCitaController` | `api/EstadosCita` | `GET`, `GET {id}` | Público |
| `RolesController` | `api/Roles` | `GET`, `GET {id}` | Público |
| `HorariosAtencionController` | `api/HorariosAtencion` | `GET profesional/{id}` (público); `POST`, `PUT sincronizar-semana`, `DELETE {id}` | Mixto |
| `FotosPortfolioController` | `api/FotosPortfolio` | `GET profesional/{id}`, `GET {id}` (públicos); `POST`, `PATCH {id}`, `DELETE {id}` | Mixto |
| `ResenasController` | `api/Resenas` | `GET`, `GET {id}`, `GET cita/{id}`, `GET profesional/{id}` (públicos); `POST`, `DELETE {id}` | Mixto |
| `FavoritosController` | `api/Favoritos` | `GET mis-favoritos`, `GET comprobar/{idPro}`, `POST`, `DELETE {idPro}` | `[Authorize]` |
| `NotificacionesController` | `api/Notificaciones` | `GET (?soloNoLeidas)`, `GET contador-no-leidas`, `PATCH {id}/leer`, `PATCH leer-todas`, `DELETE {id}` | `[Authorize]` |
| `ReportesUsuariosController` | `api/ReportesUsuarios` | `GET (?estado)`, `GET {id}`, `POST`, `PATCH {id}/resolver` | `[Authorize]` |

### 7.2 Mapa de Rutas UI

#### `OficiosApp.Web` (Blazor Server + MudBlazor)
| Ruta | Archivo | Rol / Acceso | Función |
| :--- | :--- | :--- | :--- |
| `/` y `/login` | `Login.razor` | Público | Inicio de sesión y redirección por rol |
| `/registro` | `Registro.razor` | Público | Alta de nueva cuenta |
| `/explorar` y `/home` | `Explorar.razor`, `Home.razor` | General | Vista pública / exploración web |
| `/admin` | `AdminDashboard.razor` | Admin (`IdRol == 1`) | Métricas globales (usuarios por rol, categorías, ciudades) y accesos |
| `/admin/usuarios` | `GestionUsuarios.razor` | Admin (`IdRol == 1`) | Listado, búsqueda, filtro por rol, edición de cuenta/rol y baja |
| `/admin/categorias` | `GestionCategorias.razor` | Admin (`IdRol == 1`) | ABM y activación/desactivación de rubros |
| `/admin/zonas` | `GestionZonas.razor` | Admin (`IdRol == 1`) | ABM de ciudades de cobertura agrupadas y filtradas por provincia |

#### `OficiosApp.Mobile` (.NET MAUI Blazor Hybrid)
| Ruta | Archivo | Rol | Función |
| :--- | :--- | :--- | :--- |
| `/` y `/login` | `Login.razor` | Público | Login y ruteo automático a `/home-cliente` o `/home-profesional` |
| `/registro` | `Registro.razor` | Público | Registro eligiendo rol Cliente o Profesional |
| `/home-cliente` | `HomeCliente.razor` | Cliente | Selector persistente de ciudad (`SelectorCiudad`), grilla de categorías filtrada por ciudad y urgencias |
| `/resultados/{IdCategoria}` y `/explorar` | `ResultadosCategoria.razor` | Cliente | Listado de profesionales filtrados por categoría, ciudad y urgencia |
| `/urgencias` | `Urgencias.razor` | Cliente | Profesionales con `DisponibleUrgencia = true` filtrados por ciudad y rubro |
| `/profesional/{IdProfesional}` | `DetalleProfesional.razor` | Cliente | Ficha del profesional, ciudades de cobertura, horarios y solicitud de cita |
| `/solicitudes` y `/citas` | `Solicitudes.razor` | Cliente | Seguimiento y cancelación de solicitudes enviadas |
| `/home-profesional` | `HomeProfesional.razor` | Profesional | Tablero operativo con resumen de agenda y accesos de configuración |
| `/solicitudes-profesional` | `SolicitudesProfesional.razor` | Profesional | Gestión de citas recibidas (confirmar, completar, cancelar) |
| `/perfil-profesional` | `PerfilProfesional.razor` | Profesional | Edición de biografía, tarifa base y estado de urgencia |
| `/mis-categorias` | `MisCategorias.razor` | Profesional | Selección de oficios ofrecidos |
| `/mis-zonas` | `MisZonas.razor` | Profesional | Selección de ciudades por provincia (La Pampa por defecto), buscador y chips multi-provincia |
| `/mis-horarios` | `MisHorarios.razor` | Profesional | Configuración de franjas horarias por día de la semana |

---

## 8. Banco de Preguntas Típicas de Defensa (y cómo responderlas bien)

### 1. *¿Por qué separaron la solución en 7 proyectos en lugar de hacer todo en uno o dos?*
> **Respuesta modelo:** Aplicamos **Clean Architecture / arquitectura en capas** para desacoplar el negocio de la infraestructura y compartir contratos. `Domain` define el núcleo sin dependencias externas; `Application` contiene los casos de uso; `Infrastructure` encapsula EF Core y MySQL; `Shared` comparte los DTOs y `BaseResponse<T>` entre los 3 ejecutables (`API`, `Web` y `Mobile`). Así podemos mantener una única fuente de verdad para las reglas de negocio mientras soportamos Web y Mobile en paralelo.

### 2. *¿Qué ventaja tiene usar `UnitOfWork` si Entity Framework Core ya implementa ese patrón en `DbContext`?*
> **Respuesta modelo:** Es cierto que `DbContext` internamente ya actúa como Unit of Work y `DbSet` como Repository. Envolverlos detrás de `IUnitOfWork` e `IGenericRepository<T>` en `Domain` sirve para cumplir con el **Principio de Inversión de Dependencias (DIP)**: la capa `Application` no tiene referencia directa a EF Core ni a `ApplicationDbContext`, lo que facilita hacer pruebas unitarias con *mocks* de `IUnitOfWork` y evita que código SQL/EF se filtre en los servicios de negocio.

### 3. *¿Por qué `Cliente` y `Profesional` son tablas separadas de `Usuario` con relación 1:1 en vez de poner todos los campos en `Usuario`?*
> **Respuesta modelo:** Para mantener la base normalizada y evitar una tabla `Usuarios` con decenas de columnas nulas según el rol. `Usuario` almacena identidad y credenciales comunes (email, hash, teléfono, rol), mientras que `Cliente` y `Profesional` extienden esa identidad compartiendo el mismo `IdUsuario` como PK y FK. Además, si un usuario cambia o amplía su rol, su perfil específico se crea sin alterar su cuenta base.

### 4. *En `ApplicationDbContext` pusieron varios `OnDelete(DeleteBehavior.Restrict)` y un `SetNull`. ¿Por qué no todo en `Cascade`?*
> **Respuesta modelo:** Primero porque SQL prohíbe múltiples rutas de borrado en cascada hacia la misma tabla (por ejemplo, `Cita` y `Favorito` referencian dos veces a `Usuario` a través de `Cliente` y `Profesional`, y `ReporteUsuario` lo referencia tres veces). Segundo, por una regla de negocio: no queremos que borrar un usuario elimine silenciosamente el historial de citas o reportes de auditoría; por eso también usamos baja lógica (`Activo`).

### 5. *¿Cómo garantizan la seguridad de las contraseñas y de las peticiones a la API?*
> **Respuesta modelo:** Las contraseñas se hashean con **BCrypt** (que agrega *salt* único y factor de trabajo configurable, nunca texto plano). Al autenticarse, `TokenService` emite un **JWT firmado con HMAC-SHA256** que incluye `NameIdentifier` y `IdRol` con expiración (`ValidateLifetime = true`). Los secretos (`DefaultConnection`, `Jwt:Key`, `AdminSeed`) se gestionan por **User Secrets / variables de entorno**, nunca hardcodeados en Git. En los endpoints protegidos (`[Authorize]`), la API toma el `IdUsuario` directamente del token validado, evitando suplantación de identidad.

### 6. *¿Por qué eligieron JWT en vez de Cookies de sesión?*
> **Respuesta modelo:** Porque la misma API debe atender a **dos clientes heterogéneos**: una Web Blazor Server y una App nativa MAUI (Android/Windows). Las cookies están atadas al navegador y presentan fricción con apps móviles y CORS. JWT es *stateless*, viaja en el header estándar `Authorization: Bearer`, funciona idéntico en HTTP desde Mobile y Web, y no requiere mantener estado de sesión en la memoria del servidor API.

### 7. *¿Qué diferencia hay entre `OficiosApp.Web` (Blazor Server) y `OficiosApp.Mobile` (.NET MAUI Blazor Hybrid)?*
> **Respuesta modelo:** Aunque ambos usan sintaxis Razor/C# y comparten `OficiosApp.Shared`, su modelo de ejecución es distinto:
> - **Blazor Server (`Web`)** ejecuta el código C# en el servidor y sincroniza la UI con el navegador vía **SignalR**. La sesión se guarda en `ProtectedLocalStorage` y se expone con `CustomAuthStateProvider`.
> - **MAUI Blazor Hybrid (`Mobile`)** empaqueta el runtime .NET dentro de una app nativa Android/Windows y renderiza el HTML/CSS en un `BlazorWebView` local con acceso a APIs nativas del dispositivo (como `SecureStorage`). Las llamadas salientes pasan por `MobileAuthHeaderHandler` (`DelegatingHandler`).

### 8. *¿Qué hace exactamente `ExceptionMiddleware` y por qué es buena práctica?*
> **Respuesta modelo:** Es un middleware global al principio del pipeline que envuelve `await _next(context)` en un `try/catch`. Si ocurre cualquier fallo inesperado, **Serilog** guarda la traza completa en los logs del servidor y el cliente recibe una respuesta JSON estructurada según el estándar **RFC 7807 (`ProblemDetails`)** con estado `500`. Además distingue entornos: en desarrollo muestra el detalle del error, pero en producción devuelve un mensaje genérico para no filtrar vulnerabilidades ni nombres de tablas.

### 9. *¿Cómo resolvieron que la App Mobile funcionara tanto en Emulador Android como en Windows Machine?*
> **Respuesta modelo:** Dos ajustes clave: en `OficiosApp.Mobile.csproj` habilitamos `<WindowsAppSDKSelfContained>true</WindowsAppSDKSelfContained>` condicionado al target Windows (necesario cuando `WindowsPackageType=None` para que Windows App SDK no falle al iniciar sin paquete MSIX), y en `TokenService.cs` implementamos un *fallback* automático a archivo local JSON en `LocalApplicationData` cuando `SecureStorage.Default` no está disponible en Windows sin empaquetar, manteniendo `SecureStorage` intacto en Android.

### 10. *¿Por qué cambiaron las "zonas/barrios" por un modelo `Provincia → Ciudad` cargando La Pampa completa?*
> **Respuesta modelo:** En la práctica un trabajador de oficio no se limita a un único barrio, sino a una o varias localidades (por ejemplo, Santa Rosa y Toay, o General Pico y alrededores). Modelarlo como `Provincia (1) → (N) Zona (Ciudad)` con índice único `(IdProvincia, Nombre)` mantiene intacta la tabla puente `ProfesionalZona` sin migraciones destructivas, deja la estructura lista para las **24 provincias** del país y arranca con **60 localidades de La Pampa** sembradas automáticamente en `DataSeeder`. Además, el cliente elige su ciudad una sola vez (`UbicacionService` + `SelectorCiudad`) y toda la app (categorías, resultados y urgencias) se filtra automáticamente.

### 11. *¿Cómo separan la configuración de Desarrollo y Producción sin exponer contraseñas en GitHub?*
> **Respuesta modelo:** Aprovechamos el sistema de configuración por entorno de ASP.NET Core (`ASPNETCORE_ENVIRONMENT`): `appsettings.json` solo contiene configuración no sensible (Serilog y logging); en desarrollo local la API carga `appsettings.Development.json` + `User Secrets`, y al publicar en MonsterASP (`Production`) lee `appsettings.Production.json`. Ambos archivos con credenciales reales están excluidos en `.gitignore`, por lo que nunca se suben contraseñas ni claves JWT al repositorio.

### 12. *¿Qué mejoras o puntos de evolución técnica identifican para una versión futura? (Pregunta trampa de madurez técnica)*
*(Responder esto con criterio profesional suma muchísimos puntos en una defensa)*:
1. **Autorización granular por roles en API:** actualmente varios controllers administrativos usan `[Authorize]` y la validación de rol (`IdRol == 1`) se aplica en la Web; en una siguiente iteración conviene reforzar los endpoints de escritura de `Usuarios`, `Categorias` y `Zonas` con políticas `[Authorize(Policy = "SoloAdmin")]` evaluando el claim `IdRol` directamente en el backend.
2. **Consultas filtradas en base de datos en lugar de en memoria:** en algunos servicios (como `AuthService` o `CitaService`) hoy se llama a `ObtenerTodosAsync()` y se filtra con LINQ en memoria; reemplazarlo por `BuscarAsync(predicado)` en el repositorio (que ya existe en `IGenericRepository<T>`) o repositorios específicos con `.Include()` y paginación mejoraría el rendimiento al escalar a miles de registros.
3. **Validación estricta de `Issuer`/`Audience` en JWT y Refresh Tokens:** habilitar `ValidateIssuer` y `ValidateAudience` en producción y sumar Refresh Tokens con revocación.
4. **Tests automatizados y almacenamiento de imágenes en nube:** agregar pruebas unitarias con xUnit/Moq sobre `OficiosApp.Application` y almacenamiento Blob/S3 para `FotosPortfolio`.

---

## 9. Plan Sugerido de Repaso Rápido (antes de rendir)

1. **Día 1 — Mapa mental (Secciones 1, 2 y 3):** aprenderte de memoria los 7 proyectos, qué hace cada uno y qué referencia a qué (poder dibujar el diagrama de capas en un pizarrón).
2. **Día 2 — Datos y Flujos (Secciones 4, 5 y 6):** repasar el diagrama ER (18 entidades, 1:1 `Usuario` ↔ `Profesional`/`Cliente`, `Provincia → Zona`, las 3 claves compuestas y `HistorialEstadoCita`) y poder explicar en voz alta el recorrido de un Login y de una Cita desde el botón hasta MySQL.
3. **Día 3 — Simulacro de defensa (Sección 8):** practicar en voz alta las 12 preguntas de defensa y tener abiertos en el IDE 5 archivos "estrella" por si el tribunal pide ver código en vivo:
   - `OficiosApp.API/Program.cs` (pipeline + DI + JWT + Seeder)
   - `OficiosApp.Infrastructure/Data/ApplicationDbContext.cs` (Fluent API)
   - `OficiosApp.Application/Services/CitaService.cs` (lógica + UnitOfWork + historial)
   - `OficiosApp.Web/Services/CustomAuthStateProvider.cs` (autenticación Blazor Server)
   - `OficiosApp.Mobile/MauiProgram.cs` + `MobileAuthHeaderHandler.cs` (MAUI Blazor Hybrid + DelegatingHandler)

