# /terminer-tache.md : vérifier, cocher, préparer le commit

1. Vérifications (montre la sortie de chaque commande, ne dis pas « ça passe » sans l'avoir lancée) :
   - si `backend/` a changé, depuis `backend/` : `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` ;
   - si `frontend/` a changé, depuis `frontend/` : `npm.cmd run lint`, `npm.cmd run format:check`, `npm.cmd run test`, `npm.cmd run build`.
   Si une commande échoue : corrige, relance. Deux échecs identiques → stop et explique.
2. `git status` et `git diff --stat` : vérifie qu'aucun fichier hors de la tâche n'a changé (migrations existantes, `.github/`, `*.csproj`, `package.json`…). Si c'est le cas, signale-le avant d'aller plus loin.
3. Dans `docs/03-etapes-de-realisation.md` : coche la case (`- [ ]` → `- [x]`) et mets à jour le tableau « Où en sommes-nous ? » (dernière tâche, prochaine tâche, date du jour JJ/MM/AAAA).
4. Mets à jour `memory-bank/activeContext.md` et `memory-bank/progress.md`.
5. Vérifie que tu n'es pas sur `main` (`git branch --show-current`), puis `git add` des fichiers de la tâche seulement et propose le commit, **sans** trailer IA :
   `git commit -m "feat(projects): add Project entity and migration"`
   Attends l'accord de l'utilisateur avant de lancer le commit. Ne pousse pas.
