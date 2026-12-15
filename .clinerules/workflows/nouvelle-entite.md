# /nouvelle-entite.md : ajouter une entité EF Core et sa migration

Entrée : le nom de l'entité et ses champs (sinon, lis `docs/02-projet-detaille.md` §5).

1. Domaine : crée `backend/src/FlowLens.Domain/<Feature>/<Entite>.cs` (copie la forme de `Domain/Users/RefreshToken.cs` : `Guid Id`, propriétés simples, `DateTime CreatedAt`). Un enum = un fichier séparé.
2. Configuration : crée `backend/src/FlowLens.Infrastructure/Persistence/Configurations/<Entite>Configuration.cs` (copie `RefreshTokenConfiguration.cs`) : `ToTable("<snake_pluriel>")`, clé, longueurs max, `IsRequired()`, index uniques, relation et `OnDelete(DeleteBehavior.Cascade)` vers `User` si l'entité appartient à un utilisateur. Enum stocké en texte : `.HasConversion<string>().HasMaxLength(30)`.
3. DbContext : ajoute `public DbSet<Entite> Entites => Set<Entite>();` dans `AppDbContext.cs` (rien d'autre).
4. Si l'entité appartient à un utilisateur : applique la skill `isolation-utilisateur`.
5. `cd backend` puis `dotnet build`. Corrige jusqu'à 0 erreur.
6. Migration : suis la skill `ef-core-migration` (nom en PascalCase, ex. `AddProjects`). Relis le fichier généré : il ne doit **que** créer/modifier ce qui concerne l'entité.
7. `dotnet test` puis `dotnet format --verify-no-changes`.
8. Résume les fichiers créés/modifiés et propose `/terminer-tache.md`.
