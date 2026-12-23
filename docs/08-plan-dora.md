# FlowLens — Plan de réalisation de l'étape 3.1 : métriques DORA

> Statut : **terminé** le 23/12/2026, fusionné ([PR 30](https://github.com/aggniomar/flowlens/pull/30)). La conception ([`07-conception-dora.md`](07-conception-dora.md)) dit *quoi* construire ; ce plan dit *dans quel ordre* et *dans quels fichiers*.
> Une case cochée = tâche terminée et testée.

**Méthode** : pour chaque tâche, écrire d'abord les tests, les voir échouer, écrire le code, les voir passer, puis faire le commit.

## Règles valables partout

- Aucun paquet NuGet ou npm à ajouter. Pas de Docker Compose.
- Une métrique non calculable n'est jamais 0 (RG-15). Dates en UTC.
- Aucun événement → `UNAVAILABLE` avec un motif ; quelques-uns, mais sous le minimum → `INSUFFICIENT_DATA` avec le compteur ; sinon `DIRECT` ou `PROXY`.
- Messages affichés en français, commentaires du code en anglais, comme dans le reste du projet.
- Les tests d'API utilisent des dates de **novembre 2026** : la période est coupée à « maintenant », des dates futures fausseraient les fréquences.
- Commits au nom de l'utilisateur, sans autre mention.

## Fichiers

| Fichier | Rôle |
|---|---|
| `Domain/Activity/Commit.cs` (modifié) | `string? ParentShas` : shas séparés par des virgules, `""` = aucun parent, `null` = inconnu |
| `Application/Metrics/CommitHistory.cs` (nouveau) | retrouver les commits de chaque déploiement |
| `Application/Metrics/DoraFormulas.cs` (nouveau) | formules pures |
| `Application/Metrics/DoraLevels.cs` (nouveau) | seuils des niveaux, lus dans `appsettings.json` |
| `Application/Metrics/DoraMetricsResponse.cs`, `IDoraMetricsService.cs` (nouveaux) | contrat de l'API |
| `Infrastructure/Metrics/DoraMetricsService.cs` (nouveau) | lire la base, choisir la source, assembler, cache |
| `Api/Controllers/MetricsController.cs` (modifié) | route `/metrics/dora` |
| `features/projects/DoraCard.tsx`, `ProjectDora.tsx`, `ProjectDashboard.tsx` (nouveaux) | une carte ; les 5 cartes ; période partagée entre DORA et Activité |

---

## Tâche 1 — Enregistrer les parents des commits

**Modifier** : `Commit.cs`, `CommitConfiguration.cs`, `RemoteActivity.cs`, `GitHubProvider.cs`, `GitLabProvider.cs`, `SyncOrchestrator.cs`. **Créer** : migration `AddCommitParents`. **Tests** : `SyncTests.cs`.

**Produit** : `Commit.ParentShas` ; `RemoteCommit(string Sha, string? AuthorLogin, string? AuthorName, DateTime AuthoredAt, IReadOnlyList<string> Parents, int? Additions, int? Deletions)`, où `IsMerge` devient une propriété calculée : `Parents.Count > 1`.

- [x] Tests, qui doivent d'abord échouer :
  - `Sync_StoresTheParentsOfGitHubCommits` : fusion → `"b2,c3"`, commit normal → `"a1"`, premier commit → `""`.
  - `Sync_StoresTheParentsOfGitLabCommits` : même vérification avec `parent_ids`.
  - `Sync_FillsTheParentsOfCommitsCollectedBefore` : un commit en base avec `ParentShas = null` est complété à la synchronisation suivante, sans nouvel appel pour ses lignes.
- [x] Écrire le code et créer la migration (`dotnet ef migrations add AddCommitParents`). Elle ne doit contenir qu'un `AddColumn` nullable.
- [x] Tous les tests passent, y compris ceux des commits de fusion, inchangés.
- [x] Commit : `feat: store the parents of each commit`

## Tâche 2 — Retrouver les commits d'un déploiement

**Créer** : `CommitHistory.cs`, `CommitHistoryTests.cs`.

**Produit**
- `record CommitNode(string Sha, IReadOnlyList<string> Parents, DateTime AuthoredAt, bool IsMerge)`
- `static IReadOnlyList<double> CommitHistory.LeadTimes(IEnumerable<CommitNode> commits, IEnumerable<(string? Sha, DateTime At)> deployments, DateTime? since, DateTime until)` : les délais, en heures, des commits livrés par les déploiements de la période.

**Algorithme** : trier les déploiements par date et garder un ensemble « déjà vus ». Pour chacun, parcourir les parents depuis son sha avec une pile (pas de récursion : un long historique la ferait déborder). Le premier déploiement dont le sha est connu sert de départ et ne compte pas. Un sha inconnu est ignoré.

- [x] Tests, qui doivent d'abord échouer :
  - `BranchWrittenBeforeADeploymentButMergedAfter_BelongsToTheNextOne` : l'exemple lundi/mardi/mercredi → 48 h.
  - `FirstDeployment_IsOnlyTheStartingPoint` : un seul déploiement → aucun délai.
  - `UnknownFirstSha_DoesNotCountTheWholePast` : premier sha inconnu, deuxième connu → aucun délai.
  - `RollbackToAnOlderVersion_AddsNothing`.
  - `CommitDeployedTwice_CountsOnce`.
  - `MergeCommits_AreLeftOut`.
  - `DeploymentsBeforeThePeriod_AreWalkedButNotCounted`.
  - `CommitDatedAfterItsDeployment_CountsAsZero` : horloge décalée, jamais de délai négatif.
  - `LongHistory_DoesNotOverflow` : 50 000 commits à la suite.
- [x] Écrire le code, tests verts.
- [x] Commit : `feat: find the commits contained in each deployment`

## Tâche 3 — Les formules et les niveaux

**Créer** : `DoraFormulas.cs`, `DoraLevels.cs`, `DoraMetricsResponse.cs`, `DoraFormulasTests.cs`.

**Produit**
- `record DoraMetric(string Key, double? Value, string Unit, string Basis, string? Level, int Events, int Required, string? Reason)`
- `record DoraMetricsResponse(Guid ProjectId, DateTime? From, DateTime To, string DeploymentSource, IReadOnlyList<DoraMetric> Metrics)`
- `DoraFormulas` : `bool IsProduction(string? environment)` ; `bool? Succeeded(string? status)` (`null` = à ignorer) ; `double PerWeek(int count, DateTime start, DateTime end)` ; `IReadOnlyList<double> RecoveryHours(IEnumerable<(string Group, DateTime At, bool Success)> outcomes, DateTime? since, DateTime until)` ; `bool IsRework(string title, string? branch)` ; `DoraMetric Measure(string key, string unit, string basis, double? value, int events, int required, string noDataReason, Func<double, string>? level)`
- `DoraLevels` : `string Frequency(double perWeek)`, `LeadTime(double hours)`, `FailureRate(double percent)`, `Recovery(double hours)` → `ELITE`, `HIGH`, `MEDIUM` ou `LOW`

| Clé | Unité | Minimum |
|---|---|---|
| `deploymentFrequency` | `per_week` | 1 |
| `changeLeadTime` | `hours` | 3 |
| `changeFailureRate` | `percent` | 5 |
| `failedDeploymentRecoveryTime` | `hours` | 3 |
| `deploymentReworkRate` | `percent` | 5 |

- [x] Tests, qui doivent d'abord échouer :
  - Environnement : `production`, `Prod`, `production/web`, `prod-eu` oui ; `staging`, `product-demo`, `preprod`, vide non.
  - État : `success`, `inactive` → réussi ; `failure`, `failed`, `error` → échec ; `in_progress`, `queued`, `canceled`, `null` → ignoré.
  - Fréquence : 2 en 14 jours → 1 ; période de 2 heures → comptée comme un jour.
  - Rétablissement : échec 10 h, échec 11 h, réussite 13 h → un seul incident de 3 h ; échec jamais réparé → rien ; deux environnements ne se mélangent pas ; un incident commencé avant la période n'est pas compté.
  - Reprise : « Revert … », `hotfix/login`, `fix!: …`, `fix(api)!: …` oui ; `fix: …` non.
  - Niveaux, à chaque limite : fréquence 7,1 / 7 / 1 / 0,9 / 7÷30 / 0,2 ; délai 23,9 / 24 / 168 / 169 / 720 / 721 ; échecs 5 / 5,1 / 10 / 10,1 / 15 / 15,1 ; rétablissement 0,9 / 1 / 23,9 / 24 / 168 / 169.
  - Minimums : 0 événement → `UNAVAILABLE` et motif ; 2 sur 3 → `INSUFFICIENT_DATA`, valeur vide ; 3 sur 3 → valeur ; idem 4 et 5.
- [x] Écrire le code, tests verts.
- [x] Commit : `feat: add the DORA formulas and performance levels`

## Tâche 4 — Le service, le cache et la route

**Créer** : `IDoraMetricsService.cs`, `DoraMetricsService.cs`, `DoraMetricsTests.cs`. **Modifier** : `MetricsController.cs`, `DependencyInjection.cs`, `appsettings.json` (section `Dora`).

**Consomme** : tâches 1 à 3. **Produit** : `Task<Result<DoraMetricsResponse>> GetAsync(Guid projectId, DateTime? since, DateTime? until, CancellationToken cancellationToken = default)` et `GET /api/v1/projects/{id}/metrics/dora?from&to`.

**Ordre dans le service** : vérifier la période → vérifier le projet (filtre par utilisateur) → arrondir la période aux 5 minutes (début vers le bas, fin vers le haut) → lire le cache → sinon calculer. Clé du cache : dépôt, `LastSyncedAt`, début, fin.

**Motifs affichés**

| Cas | Texte |
|---|---|
| Aucune source | « Aucun déploiement, release ni pipeline de livraison trouvé » |
| Aucun déploiement dans la période | « Aucun déploiement sur la période » |
| Parents inconnus | « Relancez une analyse pour calculer ce délai » |
| Aucun commit livré | « Aucun commit livré sur la période » |
| Aucune PR | « Aucune PR fusionnée sur la période » |
| Aucun pipeline | « Aucun pipeline CI détecté » |
| Aucun échec | « Aucun échec sur la période » |

- [x] Tests, qui doivent d'abord échouer :
  - `Dora_WithProductionDeployments_IsDirect` : 5 déploiements dont 1 en échec, valeurs exactes des 5 métriques.
  - `Dora_CountsReplacedDeploymentsAsSuccesses` : états `inactive`.
  - `Dora_FallsBackToReleases` (pré-versions ignorées), `Dora_FallsBackToDeliveryPipelines` (branche par défaut seulement) → `PROXY`.
  - `Dora_SourceDoesNotChangeWithThePeriod`.
  - `Dora_OfAnEmptyRepository_IsUnavailableNeverZero`, et de même sans dépôt.
  - `Dora_BelowTheMinimum_IsInsufficient` : 2 PR fusionnées → `INSUFFICIENT_DATA`, 2 sur 3.
  - `Dora_WithUnknownParents_AsksForANewAnalysis`.
  - `Dora_OfAYoungProject_DividesByItsAge` : premier commit il y a 10 jours, période de 30 jours.
  - `Dora_IsFreshAfterASync` : nouveau déploiement et `LastSyncedAt` changé → nouveau résultat ; sans changement → résultat du cache.
  - `Dora_OfAnotherUsersProject_IsNotFound`, **même quand le résultat est déjà en cache**.
  - `Dora_WithFromAfterTo_Returns400`.
- [x] Écrire le code, puis tous les tests du backend et `dotnet format --verify-no-changes`.
- [x] Commit : `feat: expose the DORA metrics of a project`

## Tâche 5 — Les cartes de la page du projet

**Créer** : `DoraCard.tsx`, `ProjectDora.tsx`, `ProjectDashboard.tsx` et leurs tests. **Modifier** : `api/types.ts`, `metricsApi.ts`, `ProjectActivity.tsx` (reçoit la période), `ProjectPage.tsx` (affiche `ProjectDashboard`).

**Produit** : `metricsApi.dora(projectId, period)` ; `formatMetric(metric: DoraMetric): string`. La date de dernière synchronisation entre dans `metricsQueryKey` : aujourd'hui, les indicateurs ne se rechargent pas seuls à la fin d'une analyse.

Infobulle : `Popover` de `@base-ui/react`, déjà installé ; il s'ouvre au clic, au toucher et au clavier.

- [x] Tests, qui doivent d'abord échouer :
  - Une carte affiche valeur, unité, niveau et badge ; « Données insuffisantes » et « 2 / 5 » ; « N/A » et son motif, jamais « 0 ».
  - Un vrai 0 % s'affiche « 0 % ».
  - Le bouton (i) ouvre la formule au clavier.
  - Changer la période recharge DORA **et** Activité.
  - Une erreur DORA n'empêche pas d'afficher Activité.
  - Les indicateurs se rechargent à la fin d'une analyse.
- [x] Écrire le code, puis `npm run lint`, `format:check`, `test`, `build`.
- [x] Commit : `feat: show the DORA metrics on the project page`

## Tâche 6 — Les deux valeurs dans « Mes projets »

**Modifier** : `ProjectCard.tsx`, `ProjectsPage.test.tsx`.

- [x] Tests, qui doivent d'abord échouer : une carte analysée affiche la fréquence et le délai sur 30 jours ; « N/A » si non calculable ; un projet jamais analysé ne fait aucune demande ; une erreur DORA laisse la carte utilisable.
- [x] Écrire le code, tests verts.
- [x] Commit : `feat: show deployment frequency and lead time on project cards`

## Tâche 7 — Vérifier et documenter

- [x] Appliquer la migration sur une base PostgreSQL et lancer le site en local ; regarder la page avec des données réelles ou semées, sur grand écran et sur mobile.
- [x] Recompter à la main les chiffres de notre dépôt (`git log` et l'API de GitHub) et comparer.
- [x] Relire tout le changement avant de le proposer.
- [x] Mettre à jour `05-indicateurs.md` (section 9 : chaque métrique, sa formule, son fichier), `02-projet-detaille.md` (section 8), `03-etapes-de-realisation.md` (cases et journal), `memory-bank/activeContext.md`.
- [x] Commit : `docs: document the DORA metrics`

## Commandes Git de l'étape

À chaque tâche, `git add` avec les fichiers de la tâche, puis `git commit -m "…"` avec le message écrit ci-dessus. À la fin :

```powershell
git push -u origin feat/3-1-dora
```

L'utilisateur ouvre et fusionne la PR. Après la mise en ligne, il clique sur « Resynchroniser » une fois par projet.

## Points à surveiller à la relecture

1. Une période personnalisée qui se termine dans le futur ne doit pas diluer la fréquence (tâche 4).
2. Un dépôt sans branche par défaut connue ne doit pas provoquer d'erreur (tâche 4).
3. Une PR sans date de premier commit est ignorée dans le délai PROXY (tâche 4).
4. Des déploiements en production tous en échec : la source suivante est utilisée (tâche 4).
5. Un nom de pipeline absent, fréquent chez GitLab, ne doit pas provoquer d'erreur (tâche 4).

Chacun de ces cas a son test dans `DoraMetricsTests.cs`.
