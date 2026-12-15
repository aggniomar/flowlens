---
name: ef-core-migration
description: Créer, vérifier et appliquer une migration EF Core dans FlowLens (PostgreSQL). À utiliser chaque fois qu'une entité, une colonne, un index ou une table change dans backend/, ou quand l'utilisateur parle de migration ou de base de données.
---

# Migration EF Core (FlowLens)

## Règles absolues
- Ne **jamais** modifier, renommer ou supprimer une migration déjà présente dans `backend/src/FlowLens.Infrastructure/Persistence/Migrations/` (elles sont appliquées chez les deux développeurs et sur GitHub).
- Ne jamais lancer `dotnet ef database drop`.
- Une migration par case du plan, avec un nom PascalCase qui dit ce qu'elle fait : `AddProjects`, `AddProviderCredentials`.

## Étapes (PowerShell, depuis `D:\PFA_5th\flowlens\backend`)
1. La build doit passer d'abord : `dotnet build`.
2. Créer la migration :
   ```
   dotnet ef migrations add AddProjects --project src/FlowLens.Infrastructure --startup-project src/FlowLens.Api --output-dir Persistence/Migrations
   ```
3. Formater (les fichiers générés n'ont pas le style du dépôt) : `dotnet format`.
4. **Relire** le fichier `*_AddProjects.cs` généré :
   - `Up` ne crée/modifie **que** ce que la tâche demande (aucun `DropTable`, `DropColumn` ou `RenameColumn` inattendu sur `users`, `refresh_tokens`, `user_*`) ;
   - noms de tables en snake_case, longueurs max, index uniques et clés étrangères présents ;
   - `Down` défait exactement `Up`.
   Si c'est faux : corrige la configuration, puis `dotnet ef migrations remove --project src/FlowLens.Infrastructure --startup-project src/FlowLens.Api` (**uniquement** pour la migration que tu viens de créer, jamais appliquée) et recommence.
5. Appliquer en local :
   ```
   dotnet ef database update --project src/FlowLens.Infrastructure --startup-project src/FlowLens.Api
   ```
   La sortie doit finir par `Done.`
6. `dotnet test` (les tests d'intégration utilisent une base en mémoire et ne dépendent pas de la migration, mais ils vérifient le modèle).

## Erreurs fréquentes
- `Connection string 'ConnectionStrings:Default' is missing` ou `No password has been provided` : les user-secrets ne sont pas posés. Ne les modifie pas toi-même : demande à l'utilisateur de lancer `powershell -ExecutionPolicy Bypass -File scripts/setup-dev-secrets.ps1 -DbPassword <mot de passe>`.
- `The entity type 'X' requires a primary key` : ajoute `builder.HasKey(x => x.Id);` dans la configuration.
- `Unable to create a 'DbContext'` après l'ajout d'un service dans le constructeur de `AppDbContext` : vérifie que ce service est enregistré dans `Program.cs` (l'outil utilise le conteneur DI de l'API).
- Avertissement transformé en erreur dans le fichier généré (IDE0161, etc.) : lance `dotnet format`.
