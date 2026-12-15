---
name: isolation-utilisateur
description: Faire en sorte que chaque utilisateur ne voie que ses propres données (projets, jetons, dépôts) avec un filtre global EF Core et une réponse 404 pour les données d'un autre utilisateur (EF-17, RG-02). À utiliser pour toute entité qui a un UserId ou pour la case « Filtre global EF Core » de la Phase 2.
---

# Isolation par utilisateur (FlowLens)

Principe : **chaque requête EF Core sur une entité d'utilisateur est filtrée automatiquement** sur l'utilisateur connecté. Un projet d'un autre utilisateur est donc « introuvable » → 404 (jamais 403, pour ne pas révéler qu'il existe).

## 1. Connaître l'utilisateur courant (à faire une seule fois)
- `backend/src/FlowLens.Application/Common/ICurrentUser.cs` :
  ```csharp
  namespace FlowLens.Application.Common;

  /// <summary>The authenticated user of the current request (null outside a request, e.g. background jobs).</summary>
  public interface ICurrentUser
  {
      Guid? UserId { get; }
  }
  ```
- `backend/src/FlowLens.Api/Auth/HttpCurrentUser.cs` : lit le claim `sub` (même logique que `ApiControllerBase.CurrentUserId`) via `IHttpContextAccessor` ; renvoie `null` s'il n'y a pas de requête ou pas d'utilisateur.
- `Program.cs` : `builder.Services.AddHttpContextAccessor();` et `builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();` (avant `AddInfrastructure` n'est pas nécessaire, l'ordre d'enregistrement ne compte pas).

## 2. Filtre global dans `AppDbContext`
- Ajouter `ICurrentUser currentUser` au constructeur primaire :
  `public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser) : IdentityUserContext<User, Guid>(options)`
- Propriété lue par EF à **chaque requête** (pas une valeur figée) :
  `private Guid? CurrentUserId => currentUser.UserId;`
- Dans `OnModelCreating`, **après** `ApplyConfigurationsFromAssembly` :
  `builder.Entity<Project>().HasQueryFilter(p => p.UserId == CurrentUserId);`
  (le filtre doit être dans le DbContext, pas dans la classe de configuration, pour pouvoir lire `CurrentUserId`).
- Les tests d'intégration créent le DbContext par DI : rien à changer dans `FlowLensApiFactory`.

## 3. Dans les services
- **Lecture** : `db.Projects.SingleOrDefaultAsync(p => p.Id == id, ct)` suffit ; `null` → `ProjectErrors.NotFound` (404). Ne rajoute pas `&& p.UserId == ...` partout, le filtre le fait (le garder ne casse rien).
- **Création** : renseigne toujours `UserId = currentUser.UserId!.Value` (le filtre ne remplit pas la colonne).
- **Unicité du nom par utilisateur** (RG-03) : vérifie `await db.Projects.AnyAsync(p => p.Name == name, ct)` (filtré sur l'utilisateur) → `Conflict` (409), et garde l'index unique `(UserId, Name)` en base.
- **Tâches de fond** (Hangfire, Phase 3) : pas d'utilisateur → utiliser `IgnoreQueryFilters()` explicitement et seulement là.

## 4. Test obligatoire (EF-17)
Dans les tests d'intégration : l'utilisateur A crée un projet ; l'utilisateur B fait `GET`, `PATCH` et `DELETE /api/v1/projects/{idDeA}` → **404** les trois fois ; `GET /api/v1/projects` de B ne contient pas le projet de A.
