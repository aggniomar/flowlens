# Contexte actuel (à réécrire à la fin de chaque tâche)

## Reprendre ici (22/12/2026)

**État** : `main` contient tout (PR 21 indicateurs, 22 image Docker, 23 Azure). Le premier CD a réussi : l'image `ghcr.io/aggniomar/flowlens:main` est publiée et publique. Le job `deploy` est ignoré tant que la variable GitHub `AZURE_WEBAPP_NAME` n'existe pas. **Aucun service Azure ou Brevo n'est encore créé, à notre connaissance.**

**À faire, dans l'ordre**
1. L'utilisateur suit `docs/06-deploiement.md` : sections 2, puis 4 à 11 (la section 3 est déjà faite). Il se connecte et saisit lui-même mots de passe et clés, jamais dans la discussion.
2. Vérifier le site en ligne : `/health`, `/version.txt`, inscription avec e-mail reçu, analyse de notre dépôt.
3. 3.1 Métriques DORA, sur une nouvelle branche (formules : `docs/01-cahier-des-charges.md`, sections 10.3 à 10.5).
4. Webhooks (3.2), CodeQL et Trivy (4.1), Bitbucket si le temps le permet, répétition, tags `v0.2.0` et `v1.0.0`.

**Échéance** : démonstration finale le 26/12/2026.

**Azure** : abonnement Azure for Students, 100 $ et 365 jours au 22/12. Régions autorisées : germanywestcentral (choisie), austriaeast, spaincentral, belgiumcentral, denmarkeast. App Service B1 et PostgreSQL B1ms. Si Azure bloque plus de 2 heures : Render + Neon (voir la fin du guide).

**Points non vérifiés** : App Service et PostgreSQL réels ; envoi Brevo avec une simple adresse vérifiée, sans domaine ; déploiement par profil de publication.

**Base locale** : appliquer la migration `AddDataProtectionKeys` si ce n'est pas fait (`dotnet ef database update`, voir le README).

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
- Frontend : `ProjectActivity` (chargé à la demande sous `ProjectPage` quand `lastSyncAt` existe), `PeriodPicker` (7/30/90 j, tout, personnalisée), `KpiCard`, `ActivityCharts` (Recharts + carte jour × heure en CSS), `metricsApi` (`periodQuery`, `formatHours`).
- Cline (LLM local) : chaque commande lancée par Cline repart de la racine du dépôt (le `cd` est perdu) et `&&` n'existe pas dans PowerShell 5.1 → lui donner des commandes en une ligne avec chemins complets (`dotnet build D:\PFA_5th\flowlens\backend\FlowLens.sln`).
- Astuce : si l'API tourne pendant un build, utiliser `--artifacts-path` (ou `UseArtifactsOutput`/`ArtifactsPath` pour `dotnet ef` et `dotnet run`).
