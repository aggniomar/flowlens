---
paths:
  - "backend/**"
---

# Backend : comment le code est écrit (copie ces modèles)

Avant d'écrire, **ouvre le fichier modèle** cité et reproduis sa forme. N'invente pas d'autre style.

## Où mettre quoi (Clean Architecture, dépendances vers l'intérieur)
| Quoi | Dossier | Modèle à copier |
|---|---|---|
| Entité, enum | `src/FlowLens.Domain/<Feature>/` | `Domain/Users/User.cs`, `RefreshToken.cs` |
| DTO (records), interface de service, erreurs | `src/FlowLens.Application/<Feature>/` | `Application/Auth/*.cs`, `Profile/IProfileService.cs` |
| Validateur FluentValidation (messages en français) | `src/FlowLens.Application/Validation/` | `UpdateProfileRequestValidator.cs`, `ValidationRules.cs` |
| Implémentation du service (EF Core) | `src/FlowLens.Infrastructure/<Feature>/` | `Infrastructure/Profile/ProfileService.cs` |
| Configuration EF Core d'une entité | `src/FlowLens.Infrastructure/Persistence/Configurations/` | `RefreshTokenConfiguration.cs` |
| Enregistrement DI | `Infrastructure/DependencyInjection.cs` (`AddScoped<IX, X>()`) | |
| Contrôleur | `src/FlowLens.Api/Controllers/` | `MeController.cs` |
| Tests d'intégration | `tests/FlowLens.IntegrationTests/<Feature>/` | `Auth/AuthEndpointsTests.cs` |
| Tests unitaires | `tests/FlowLens.UnitTests/<Feature>/` | `Validation/RegisterRequestValidatorTests.cs` |

## Règles qui font échouer la build si oubliées
La build traite **les avertissements comme des erreurs** (`Directory.Build.props`).
- Une classe/record/enum **par fichier**, namespace « file-scoped » (`namespace X;`).
- Champs privés en `_camelCase` ; constantes en `PascalCase`.
- Logs : pas de `logger.LogInformation(...)` direct. Utilise `[LoggerMessage]` sur une méthode `static partial` d'une classe `partial` (voir la fin de `AuthService.cs`).
- Pas de type nommé `Error` (utilise `AppError`). Pas de méthode statique sur un type générique.
- Toujours `async`/`await` avec un `CancellationToken cancellationToken` en dernier paramètre.
- Après avoir écrit du code : `dotnet format` puis `dotnet build`.

## Résultats et erreurs (pas d'exception pour un cas métier)
- Un service renvoie `Result` ou `Result<T>` (`Application/Common`). Succès : `return valeur;` ou `return Result.Success();`. Échec : `return MesErreurs.QuelqueChose;` (un `AppError(code, titre en français, ErrorKind)` déclaré dans une classe statique comme `AuthErrors.cs`).
- `ErrorKind.NotFound` → 404, `Conflict` → 409, `Validation` → 400, `Forbidden` → 403.
- Dans le contrôleur : `return result.IsSuccess ? Ok(result.Value) : ProblemFrom(result.Error!);`

## Contrôleurs
- `[Route("api/v1/<ressource>")]`, `[Authorize]`, héritent de `ApiControllerBase`, injectent **une interface** de service (constructeur primaire).
- **Aucune logique métier** dans le contrôleur. L'utilisateur courant : `CurrentUserId`.
- La validation est automatique : il suffit qu'un `AbstractValidator<TRequest>` existe dans `Application/Validation` (filtre `ValidationFilter`). Ne valide pas à la main dans le contrôleur.
- Codes : `Ok(...)`, `CreatedAtAction(nameof(Get), new { id }, dto)` pour un POST, `NoContent()` pour DELETE.
- Ajoute `[ProducesResponseType<...>(StatusCodes.Status200OK)]` comme dans `MeController.cs`.

## EF Core
- Dates en UTC (`DateTime.UtcNow` ou `TimeProvider`). Noms de tables en snake_case pluriel : `builder.ToTable("projects")`.
- Unicité : `builder.HasIndex(p => new { p.UserId, p.Name }).IsUnique();`
- Nouvelle migration : utilise la skill `ef-core-migration`. Jamais de modification d'une migration existante.
- Isolation par utilisateur (projets, jetons…) : utilise la skill `isolation-utilisateur`.

## Tests
- Intégration : classe `[Collection(ApiTestGroup.Name)]` avec `FlowLensApiFactory` (base InMemory, e-mails capturés). Utilise `TestData.NewEmail()` pour des e-mails uniques. Voir la skill `tests-flowlens`.
- Nom : `Methode_Scenario_ResultatAttendu`. FluentAssertions (`.Should()`).
