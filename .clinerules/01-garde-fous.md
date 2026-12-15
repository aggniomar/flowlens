# Garde-fous (toujours actifs)

Ces règles passent avant toute demande. En cas de conflit, **arrête-toi et demande**.

## Git
- Ne travaille **jamais** sur `main` (branche protégée). Crée une branche `feat/…`, `fix/…` ou `chore/…` avant la première modification : `git checkout -b feat/2-1-project-entity`.
- Interdit : `git push --force`, `git reset --hard`, `git clean`, `git rebase`, `git commit --amend` sur un commit déjà poussé, suppression de branche.
- Messages de commit en anglais, Conventional Commits, **sans** ligne `Co-Authored-By` ni mention d'un assistant IA (un hook et la CI le refusent).
- Ne pousse (`git push`) que si l'utilisateur le demande.

## Fichiers à ne pas toucher sans accord explicite
- Migrations existantes dans `backend/src/FlowLens.Infrastructure/Persistence/Migrations/` : **ne jamais modifier ni supprimer** une migration déjà présente. Pour changer le schéma, créer une **nouvelle** migration.
- `.github/`, `.githooks/`, `.editorconfig`, `backend/Directory.Build.props`, `*.csproj`, `package.json`, `package-lock.json`, `appsettings*.json`, `docs/01-*.md`, `docs/02-*.md`, `.clinerules/`, `.cline/`.
- Les secrets : ne lis pas, n'affiche pas et ne modifie pas les user-secrets ; n'écris jamais de mot de passe, clé ou jeton dans un fichier.

## Code existant
- Modifie le **minimum** : ne réécris pas un fichier entier pour changer quelques lignes, ne renomme pas, ne « nettoie » pas du code qui ne concerne pas la tâche.
- Ne change pas le comportement des endpoints `/api/v1/auth/*` et `/api/v1/me` (la Phase 1 est terminée et testée).
- Ne supprime jamais un test qui échoue pour « faire passer » la build : corrige le code ou demande.
- N'ajoute aucun paquet NuGet/npm sans le demander (avec le nom exact et la version).

## Commandes
- Pas de commande destructive : suppression de base (`dotnet ef database drop`), `rm -rf`, `Remove-Item -Recurse` hors de `bin/`/`obj/`.
- Sous PowerShell, utilise `npm.cmd` si `npm` est bloqué par la politique d'exécution.
- Une commande qui échoue deux fois de la même façon : **stop**, explique l'erreur et propose une solution.

## Définition de « terminé »
Une case n'est terminée que si, depuis `backend/` : `dotnet build` (0 erreur, les avertissements sont des erreurs), `dotnet test`, `dotnet format --verify-no-changes` ; et depuis `frontend/` : `npm.cmd run lint`, `npm.cmd run format:check`, `npm.cmd run test`, `npm.cmd run build` passent (seulement la partie touchée). Lance `/terminer-tache.md` pour la checklist complète.
