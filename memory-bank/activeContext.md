# Contexte actuel (à réécrire à la fin de chaque tâche)

## Reprendre ici (28/12/2026)

**État** : FlowLens est en ligne : https://flowlens-og-abfheubddnhfdhgf.austriaeast-01.azurewebsites.net. Chaque fusion sur `main` le met à jour (CI, puis CD). 3.1 DORA, guide PDF et messages du site fusionnés (PR 30 et 31), version en ligne `3e0debf`.

**À faire, dans l'ordre**
1. **Terraform et trois environnements : accepté, un seul plan B1 partagé.** Suivre `docs/10-plan-terraform.md` à partir de l'étape 1 ; rien n'est commencé. Pas à pas pour l'utilisateur : `docs/12-guide-terraform.pdf`. L'utilisateur n'a jamais utilisé Terraform : expliquer simplement, demander avant chaque installation, lire chaque `terraform plan` avec lui.
2. Projets de la classe (demande de l'encadrant, environ 14 dépôts) : tâches et constats en 3.5 et dans le journal du 28/12. L'utilisateur récupère les liens.
3. Webhooks (3.2), CodeQL et Trivy (4.1), Bitbucket si le temps le permet, répétition, tags.

**À enregistrer dans Git** : modifications de docs du 27 et du 28/12, dont `docs/11-carte-architecture/`, non commitées ; le commit local `61537c5` n'est pas poussé. `main` est protégée : passer par une branche et une PR.

**À confirmer par l'utilisateur** : « Resynchroniser » fait une fois par projet en ligne, puis cartes DORA vérifiées ; nouvelle date de démonstration (celle notée, le 26/12, est passée).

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
