# AGENTS.md - Coding standards for this project

These rules document the conventions already established in this codebase. The AI code reviewer (`gga`) uses them to validate staged changes.

## Language & runtime
- C# / .NET 6 (`net6.0`)
- ASP.NET Core Web API
- SQL Server via EF Core 6 with `EFCore.NamingConventions` (`UseLowerCaseNamingConvention`)

## Naming conventions
- Classes, methods, properties: **PascalCase**
- Local variables, parameters: **camelCase**
- Private fields: `_camelCase` with underscore prefix
- Interfaces: `IPascalCase` (`ICommand`, `IParameter`, etc.)
- Namespaces: `proyecto_backend.{Layer}` (`Models`, `Services`, `Controllers`, `Interfaces`, `Schemas`, `Dto`, `Data`, `Utils`)

## Comments & user-facing strings
- **Code comments in Spanish** (this codebase uses Spanish throughout: `// Que ignore las referencias circulares`, `// Se añade las políticas de CORS...`)
- **Swagger descriptions and validation messages in Spanish**
- **Class / property / variable identifiers stay in English**

## Project structure (where things live)
- **Entities**: `Models/` — POCO classes mapping to DB tables
- **DTOs (CRUD / request-response)**: `Schemas/` — `FooCreate`, `FooGet`, `FooUpdate` in a single `FooSchema.cs` file. **Not in `Dto/`.**
- **`Dto/`** is reserved for non-CRUD value objects (`OrderDetail`, `PurchaseInformation`)
- **Service interfaces**: `Interfaces/IFoo.cs`
- **Service implementations**: `Services/FooService.cs`
- **Controllers**: `Controllers/FooController.cs`
- **Utilities**: `Utils/`

## EF Core / database
- **`UseLowerCaseNamingConvention` only lowercases — it does NOT insert underscores.** All columns that need snake_case MUST use explicit `[Column("snake_case_name")]` attributes (the rest of the project does this)
- Foreign keys: `OnDelete(DeleteBehavior.NoAction)` (consistent with existing `Receipt.Employee` config)
- Indexes: configure in `OnModelCreating` of `CommandsContext.cs`
- The DbContext class is `CommandContext` (singular), the file is `CommandsContext.cs` (plural) — this is a pre-existing naming inconsistency, respect it

## DI / controllers
- All services registered as `Scoped` in `Program.cs`
- All controllers use `[Authorize]` (except `AuthenticationController` which handles login)
- Role-restricted endpoints use `[Authorize(Roles = "Administrador")]`
- Use `Mapster.Adapt<T>()` in controllers for entity↔DTO mapping
- `[ApiController]` + `[Route("api/[controller]")]`

## Validation & error handling
- Use `if (!ModelState.IsValid) return BadRequest(ModelState);` at controller entry
- Spanish error messages for all user-facing responses: `NotFound("Plato no encontrado")`, etc.
- Use `try/catch` in services, return `bool` or `null` rather than throwing for expected failures

## Migrations
- `Migrations/` is gitignored — do not commit migration files
- Use `dotnet ef migrations add <Name>` to generate; if the snapshot is out of sync, write the migration manually following the existing pattern

## Forbidden practices
- No hardcoded connection strings outside `appsettings.json`
- No `[Column]` snake_case attributes when `UseSnakeCaseNamingConvention` would suffice — **but note: this convention does NOT add underscores**, so they ARE needed
- No `Dto/` for CRUD types (use `Schemas/`)
- No Co-Authored-By or AI attribution in commits
