# /nouvel-endpoint.md : ajouter un groupe d'endpoints REST

Entrée : la ressource et les routes (ex. `GET/POST /projects`, `GET/PATCH/DELETE /projects/{id}`). Modèle complet à copier : la chaîne `IProfileService` → `ProfileService` → `MeController`.

1. **DTO** dans `backend/src/FlowLens.Application/<Feature>/` : un `record` par fichier (`CreateXRequest`, `UpdateXRequest`, `XResponse`).
2. **Erreurs** : `<Feature>Errors.cs` (comme `Auth/AuthErrors.cs`), ex. `NotFound` (`ErrorKind.NotFound`), `NameTaken` (`ErrorKind.Conflict`). Titres en français.
3. **Interface** `I<Feature>Service.cs` : méthodes `async` qui renvoient `Result`/`Result<T>`, `CancellationToken cancellationToken = default` en dernier.
4. **Validateurs** dans `Application/Validation/` (`AbstractValidator<CreateXRequest>`), messages en français, mêmes limites que la configuration EF.
5. **Service** dans `backend/src/FlowLens.Infrastructure/<Feature>/<Feature>Service.cs` : injecte `AppDbContext` et `TimeProvider`. Un élément introuvable (ou d'un autre utilisateur) → `NotFound`. Enregistre-le dans `Infrastructure/DependencyInjection.cs`.
6. **Contrôleur** `backend/src/FlowLens.Api/Controllers/<Feature>Controller.cs` : `[Route("api/v1/<ressources>")]`, `[Authorize]`, hérite de `ApiControllerBase`, une ligne par action (`result.IsSuccess ? ... : ProblemFrom(result.Error!)`). POST → `CreatedAtAction`, DELETE → `NoContent()`.
7. **Tests d'intégration** `tests/FlowLens.IntegrationTests/<Feature>/<Feature>EndpointsTests.cs` (skill `tests-flowlens`) : au minimum succès, 400 validation, 401 sans jeton, 404 sur l'élément d'un autre utilisateur, 409 doublon si applicable.
8. `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`. Puis `/terminer-tache.md`.
