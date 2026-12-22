# Contexte actuel (à réécrire à la fin de chaque tâche)

- Date : 22/12/2026.
- Méthode choisie par l'utilisateur : une étape = une branche, puis une explication complète ; il relit, teste et fusionne lui-même avant l'étape suivante.
- 2.1 à 2.5 sont fusionnées dans `main`. Corrections des indicateurs sur `fix/stats-accuracy`.
- Commits : liste complète relue à chaque synchronisation ; `IsMerge` = commit compté, lignes à 0.
- 2.5 : `Application/Metrics` (contrats `ActivityMetricsResponse`, `TimeseriesResponse`, `IMetricsService`, `MetricsErrors.InvalidPeriod`, formules pures `ActivityFormulas` : médiane, bus factor, part du plus actif, taille S/M/L/XL, semaine = lundi UTC). `Infrastructure/Metrics/MetricsService` : projet et dépôt trouvés via les filtres par utilisateur, puis lecture des tables d'activité par `RepositoryId` seulement ; calcul en mémoire.
- Règles de calcul : dates UTC ; période [from, to[ (to absent = maintenant, from absent = tout) ; médianes arrondies à 1 décimale, null sans données ; auteur = login, sinon nom du commit ; PR fusionnées comptées sur `MergedAt` ; « ouvertes en ce moment » et branches/bugs ouverts sans filtre de période ; branche inactive = pas de commit depuis 30 j ; CI : succès / (succès + échecs).
- API : `GET /api/v1/projects/{id}/metrics/activity?from&to` et `/metrics/timeseries?from&to` (un point par semaine, semaines vides comprises) ; 400 `invalid-period`, 404 projet d'un autre.
- Frontend : `ProjectActivity` (chargé à la demande sous `ProjectPage` quand `lastSyncAt` existe), `PeriodPicker` (7/30/90 j, tout, personnalisée), `KpiCard`, `ActivityCharts` (Recharts + carte jour × heure en CSS), `metricsApi` (`periodQuery`, `formatHours`).
- Cline (LLM local) : chaque commande lancée par Cline repart de la racine du dépôt (le `cd` est perdu) et `&&` n'existe pas dans PowerShell 5.1 → lui donner des commandes en une ligne avec chemins complets (`dotnet build D:\PFA_5th\flowlens\backend\FlowLens.sln`).
- **Prochaine étape** : relecture et fusion de `fix/stats-accuracy`, puis mise en ligne (Render + Neon + Brevo), puis 3.1 Métriques DORA.
- Astuce : si l'API tourne pendant un build, utiliser `--artifacts-path` (ou `UseArtifactsOutput`/`ArtifactsPath` pour `dotnet ef` et `dotnet run`).
