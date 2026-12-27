# Contexte actuel (à réécrire à la fin de chaque tâche)

## Reprendre ici (23/12/2026)

**État** : FlowLens est en ligne : https://flowlens-og-abfheubddnhfdhgf.austriaeast-01.azurewebsites.net. Chaque fusion sur `main` le met à jour (CI, puis CD). CD vérifié ; inscription, e-mail et analyse de notre dépôt testés par l'utilisateur.

**À faire, dans l'ordre**
1. 3.1 Métriques DORA : fusionnée et en ligne (PR 30). Cliquer sur « Resynchroniser » une fois par projet en ligne, puis vérifier les cartes (délai de livraison attendu : « < 1 h »).
2. Guide PDF `docs/09-guide-dora.pdf`, nettoyage des documents et plan Terraform : sur la branche `docs/dora-guide`, push et PR à faire par l'utilisateur. Terraform et les trois environnements (`docs/10-plan-terraform.md`, demande de l'encadrant) : en attente d'accord, ne rien commencer.
3. Webhooks (3.2), CodeQL et Trivy (4.1), Bitbucket si le temps le permet, répétition, tags `v0.2.0` et `v1.0.0`.

**Échéance** : démonstration finale le 26/12/2026.

**Hébergement** : site `flowlens-og` (App Service B1, Austria East, groupe `flowlens-rg`) ; base Neon (Francfort), car Azure PostgreSQL B1ms n'a pas pu être créé ; e-mails Brevo ; image GHCR publique. Les secrets sont dans Azure et GitHub, jamais dans le dépôt. Guide : `docs/06-deploiement.md`.

**À surveiller**
- « GitHub ne répond pas » vu une fois, réussi au second essai ; cause non confirmée (piste dans le journal du 23/12).
- Les e-mails arrivent dans les indésirables (expéditeur Gmail) : confirmer le compte de démonstration à l'avance.
- Temps de calcul gratuit de Neon et crédit Azure.

**Base locale** : appliquer les migrations `AddDataProtectionKeys` et `AddCommitParents` si ce n'est pas fait (`dotnet ef database update`, voir le README).

**PR Dependabot** : ne pas fusionner 24 et 25 (images .NET 11, alors que l'application est en .NET 10), 20 (Identity 11) ni 27 (FluentAssertions 8, licence payante pour un usage commercial). Laisser 18, 19 et 26 pour après la démonstration.

## Méthode de travail

- Une étape = une branche, puis une explication complète et simple. L'utilisateur apprend et sera interrogé à l'oral : donner aussi les questions probables et leurs réponses.
- Montrer chaque commande de commit et de fusion, et attendre son accord. Il ouvre et fusionne lui-même les PR.
- Demander avant d'ajouter un paquet NuGet ou npm, ou d'installer un logiciel. Ne pas utiliser Docker Compose (consigne de l'encadrant).
- Après chaque étape, ajouter une entrée au « Journal des sessions » de `docs/03-etapes-de-realisation.md` sans rien y effacer.

## Repères techniques

- Commits : liste complète relue à chaque synchronisation ; `IsMerge` = commit compté, lignes à 0.
- 2.5 : `Application/Metrics` (contrats `ActivityMetricsResponse`, `TimeseriesResponse`, `IMetricsService`, `MetricsErrors.InvalidPeriod`, formules pures `ActivityFormulas` : médiane, bus factor, part du plus actif, taille S/M/L/XL, semaine = lundi UTC). `Infrastructure/Metrics/MetricsService` : projet et dépôt trouvés via les filtres par utilisateur, puis lecture des tables d'activité par `RepositoryId` seulement ; calcul en mémoire.
- Règles de calcul : dates UTC ; période [from, to[ (to absent = maintenant, from absent = tout) ; médianes arrondies à 1 décimale, null sans données ; auteur = login, sinon nom du commit ; PR fusionnées comptées sur `MergedAt` ; « ouvertes en ce moment » et branches/bugs ouverts sans filtre de période ; branche inactive = pas de commit depuis 30 j ; CI : succès / (succès + échecs).
- API : `GET /api/v1/projects/{id}/metrics/activity?from&to` et `/metrics/timeseries?from&to` (un point par semaine, semaines vides comprises) ; 400 `invalid-period`, 404 projet d'un autre.
- 3.1 DORA : `DoraMetricsService` (source, cache par dépôt + `LastSyncedAt` + période arrondie à 5 min), `CommitHistory` (`Commit.ParentShas`), `DoraFormulas`, `DoraLevels` (section `Dora`) ; `GET /metrics/dora`. Conception : `docs/07-conception-dora.md`.
- Frontend : `ProjectDashboard` (chargé à la demande sous `ProjectPage` quand `lastSyncAt` existe) porte la période de `ProjectDora` et `ProjectActivity`, `PeriodPicker` (7/30/90 j, tout, personnalisée), `KpiCard`, `ActivityCharts` (Recharts + carte jour × heure en CSS), `metricsApi` (`periodQuery`, `formatHours`).
- Cline (LLM local) : chaque commande lancée par Cline repart de la racine du dépôt (le `cd` est perdu) et `&&` n'existe pas dans PowerShell 5.1 → lui donner des commandes en une ligne avec chemins complets (`dotnet build D:\PFA_5th\flowlens\backend\FlowLens.sln`).
- Astuce : si l'API tourne pendant un build, utiliser `--artifacts-path` (ou `UseArtifactsOutput`/`ArtifactsPath` pour `dotnet ef` et `dotnet run`).
