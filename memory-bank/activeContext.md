# Contexte actuel (à réécrire à la fin de chaque tâche)

- Date : 15/12/2026.
- Méthode choisie par l'utilisateur : une étape = une branche, puis une explication complète ; il relit et fusionne lui-même avant l'étape suivante. Ne pas commencer 2.4 sans son accord.
- Branches empilées : `feat/2-1-projets` → `feat/2-2-detection` → `feat/2-3-repository` (fusionner dans cet ordre).
- 2.3 faite : `ProviderCredential` (un jeton par utilisateur et par hôte, chiffré par `ITokenProtector` = Data Protection), `Repository` (un par projet), `SyncJob`, tables d'activité (`commits`, `pull_requests`, `reviews`, `pipeline_runs`, `deployments`, `releases`, `issues`, `branches`) avec index uniques pour l'idempotence ; migration `AddRepositoriesAndActivity`. Filtres globaux : credentials par `UserId`, repositories et sync_jobs via `Project.UserId`. `IGitProvider` + `GitHubProvider` / `GitLabProvider` (client `git-provider` protégé par `SsrfGuard`, pagination `Link` / `X-Next-Page`, quotas → `ProviderException`). `POST /api/v1/projects/{id}/repository` → 202 `{repositoryId, syncJobId}`, le projet passe « Analyzing ». `GET /api/v1/credentials`, `DELETE /api/v1/credentials/{id}`.
- `GitHub:PlatformToken` (user-secrets, facultatif) : jeton technique pour lire les dépôts publics de github.com.
- Nouvelles tentatives : paquet `Microsoft.Extensions.Http.Resilience` 10.11.1 (accord de l'utilisateur), `AddStandardResilienceHandler` sur le client `git-provider` : 3 tentatives exponentielles, 10 s par essai, 30 s au total. Dans les tests, délai à zéro (`PostConfigureAll`).
- **Prochaine étape** : 2.4 Analyse : Hangfire, `SyncOrchestrator` qui traite les `SyncJob` « Pending » (aujourd'hui personne ne les traite : le projet reste « En analyse »).
- Astuce : si l'API tourne pendant un build, utiliser `dotnet build --artifacts-path <dossier>` pour éviter les fichiers verrouillés.
