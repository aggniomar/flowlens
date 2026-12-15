# Contexte actuel (à réécrire à la fin de chaque tâche)

- Date : 15/12/2026.
- 2.1 Projets terminée sur la branche `feat/2-1-projets` : entité `Project` + migration `AddProjects`, filtre global EF Core sur l'utilisateur courant (`ICurrentUser` / `HttpCurrentUser`), CRUD `/api/v1/projects` (404 pour le projet d'un autre utilisateur, 409 `project-name-taken`), page « Mes projets » en cartes, page `/projects/new` (assistant étape 1).
- Reste pour la Phase 1 : répétition de la démonstration de la séance 1 et tag `v0.1.0` (fait par les humains).
- **Prochaine case** : Phase 2, 2.2 « `RepositoryLinkDetector` : normalisation des liens et hôtes connus (EF-18, EF-19) ».
- Décisions : état stocké en texte avec les valeurs `Empty`, `Analyzing`, `Ready`, `Failed`, `AccessLost` (ERREUR = `Failed`, pour éviter le mot réservé `Error`) ; `ProjectResponse` a déjà `provider`, `isPrivate`, `lastSyncAt` (null tant qu'aucun dépôt n'est lié) ; PATCH partiel (champ null = inchangé, description vide = effacée) ; les migrations sont marquées `generated_code` dans `.editorconfig` (les analyseurs ne s'y appliquent plus).
- Après la création, l'assistant ouvre `/projects/{id}` (page provisoire) : l'étape 2 « Lien du dépôt » viendra en 2.2.
