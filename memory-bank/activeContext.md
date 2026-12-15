# Contexte actuel (à réécrire à la fin de chaque tâche)

- Date : 15/12/2026.
- Méthode choisie par l'utilisateur : une étape = une branche, puis une explication complète ; il relit, teste et fusionne lui-même avant l'étape suivante. Ne pas commencer 2.5 sans son feu vert (il teste d'abord 2.4 à la main).
- 2.1, 2.2 et 2.3 sont fusionnées dans `main`. 2.4 est sur `feat/2-4-analysis`.
- 2.4 : `SyncOrchestrator` (Infrastructure/Sync) traite un `SyncJob` : vérifie l'accès (sinon Failed + projet AccessLost), puis 7 ressources dans l'ordre (`SyncResources.All` : commits, pullRequests, pipelines, deployments, releases, issues, branches), page par page depuis `sync_cursors` (curseur = début du dernier passage complet, chevauchement 5 min), UPSERT par lots de 100 sur les clés uniques. Quota → Partial + `ResumeAt` + `ISyncJobScheduler.Schedule` (même job, repris quand le quota revient). 401 → Failed, projet AccessLost, jeton Invalid. Ressource en échec (5xx après 3 tentatives) → Partial, projet Ready. Progression par ressource dans `SyncJob.Stats` (JSON).
- Exécution : Hangfire (Hangfire.AspNetCore 1.8.25, Hangfire.PostgreSql 1.21.1, Newtonsoft.Json 13.0.4 forcé pour une faille de la 11.0.1), `SyncJobRunner` sans nouvelle tentative Hangfire, 4 workers (`BackgroundJobs:WorkerCount`). Tableau `/hangfire` en développement seulement. Tests : `BackgroundJobs:Enabled=false`, `FakeSyncScheduler` + `factory.RunSyncAsync(jobId)`.
- API : `POST /api/v1/projects/{id}/sync` (202, renvoie le job en attente s'il y en a un), `GET /api/v1/projects/{id}/sync-jobs` (20 derniers), `GET /api/v1/sync-jobs/{id}`.
- Frontend : `/projects/:id` = `ProjectPage` (état, progression interrogée toutes les 2 s, « Resynchroniser » actif aussi pendant une attente de quota, « Supprimer le projet » avec confirmation) ; après l'ajout du dépôt on y arrive.
- `GitHub:PlatformToken` configuré par l'utilisateur (user-secrets) : test manuel 2.4 réussi sur un dépôt public.
- Limites connues : GitHub ne donne pas la date du dernier commit des branches ; GitHub demande 1 appel par nouveau commit (stats) et 3 par PR modifiée.
- **Prochaine étape** : 2.5 KPI d'activité (`MetricsService`), après le test manuel de l'utilisateur.
- Astuce : si l'API tourne pendant un build, utiliser `--artifacts-path` (ou `UseArtifactsOutput`/`ArtifactsPath` pour `dotnet ef` et `dotnet run`).
