# Modèles d'architecture (résumé ; détails dans `.clinerules/backend-patterns.md` et `frontend-patterns.md`)

- Clean Architecture : Domain ← Application ← Infrastructure ← Api. Pas de logique métier dans les contrôleurs.
- Use case = interface dans Application (`IProfileService`) + implémentation dans Infrastructure (`ProfileService`) qui renvoie `Result`/`Result<T>` ; erreurs métier = `AppError(code, titre FR, ErrorKind)` ; le contrôleur appelle `ProblemFrom(error)` → Problem Details (`type` = `https://flowlens.dev/errors/<code>`).
- Validation : un `AbstractValidator<T>` dans `Application/Validation` est appliqué automatiquement (`ValidationFilter`), erreurs 400 avec clés camelCase.
- Routes API sous `/api/v1`. Auth : `[Authorize]` + `CurrentUserId` (claim `sub`).
- Isolation des données : filtre global EF Core par utilisateur, 404 pour les données d'un autre (skill `isolation-utilisateur`).
- Frontend : `apiFetch` (Bearer en mémoire, refresh unique partagé, rejoue sur 401), un dossier par fonctionnalité `src/features/<x>/`, schémas Zod alignés sur les validateurs backend, `RequireAuth` pour les pages connectées.
- Tests : API en mémoire (`FlowLensApiFactory`, InMemory, e-mails capturés) ; Vitest + Testing Library.
