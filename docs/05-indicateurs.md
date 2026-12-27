# FlowLens — Guide des indicateurs

Ce guide explique chaque chiffre du tableau de bord : ce qu'il veut dire, comment il est calculé et où se trouve le code.

## 1. D'où viennent les chiffres

```text
GitHub / GitLab  →  synchronisation  →  PostgreSQL  →  calcul des KPI  →  tableau de bord
                    SyncOrchestrator    (tables)       MetricsService     ProjectActivity
```

Le tableau de bord n'interroge jamais GitHub ou GitLab : il lit ce que la **dernière synchronisation** a enregistré. Pour voir les données les plus récentes, cliquer sur « Resynchroniser ».

| Rôle | Fichier |
|---|---|
| Lecture de GitHub | `backend/src/FlowLens.Infrastructure/Providers/GitHubProvider.cs` |
| Lecture de GitLab | `backend/src/FlowLens.Infrastructure/Providers/GitLabProvider.cs` |
| Enregistrement en base | `backend/src/FlowLens.Infrastructure/Sync/SyncOrchestrator.cs` |
| Calcul des indicateurs | `backend/src/FlowLens.Infrastructure/Metrics/MetricsService.cs` |
| Formules (médiane, bus factor…) | `backend/src/FlowLens.Application/Metrics/ActivityFormulas.cs` |
| Affichage des cartes | `frontend/src/features/projects/ProjectActivity.tsx` |
| Graphiques | `frontend/src/features/projects/ActivityCharts.tsx` |

## 2. Règles communes

- **Période** : du début inclus à la fin exclue. « Tout » prend l'historique complet.
- **Médiane** : la valeur du milieu. Une seule PR restée ouverte trois mois fausse une moyenne, presque pas une médiane.
- **« — »** : aucune donnée pour calculer. Ce n'est pas la même chose que 0.
- **Dates** : enregistrées en UTC. Seule la carte jour × heure est convertie dans le fuseau du navigateur.

## 3. Commits

Seuls les commits de la **branche par défaut** (`main`) sont comptés. Un commit d'une branche non fusionnée n'apparaît pas encore.

| Carte | Signification | Calcul |
|---|---|---|
| Commits | Nombre de commits, comme sur la page GitHub du dépôt | Tous les commits de la période, commits de fusion compris |
| Lignes ajoutées / supprimées | Volume de code modifié | Somme sur les commits, **sans** les commits de fusion |
| Taille moyenne | Grosseur habituelle d'un commit | (ajouts + suppressions) ÷ nombre de commits, **sans** les commits de fusion |

**Pourquoi exclure les lignes des commits de fusion ?** Un commit de fusion (« Merge pull request #14 ») réunit une branche avec `main`. GitHub lui attribue toutes les lignes de la branche, déjà comptées dans les commits de cette branche. Les additionner compterait le même travail deux fois.

**Pourquoi relire toute la liste à chaque synchronisation ?** Un commit garde sa date d'écriture. Une branche écrite lundi et fusionnée mercredi apporte donc des commits datés de lundi : demander seulement « les commits depuis mardi » les manquerait. La liste coûte une requête pour 100 commits, et les commits déjà connus ne sont pas retéléchargés.

## 4. Contributeurs

| Carte | Signification | Calcul |
|---|---|---|
| Contributeurs actifs | Personnes ayant fait au moins un commit | Auteurs distincts (compte GitHub, sinon nom inscrit dans le commit) |
| Jours actifs | Régularité du travail | Jours distincts (UTC) avec au moins un commit |
| Bus factor | Risque de dépendre de trop peu de personnes | Nombre minimal d'auteurs cumulant 50 % des commits. 1 = le projet repose sur une seule personne |
| Part du plus actif | Équilibre de l'équipe | Commits du plus actif ÷ total |

Ces chiffres décrivent l'activité du dépôt. Ils ne mesurent pas la valeur d'une personne.

## 5. Pull requests (merge requests sur GitLab)

| Carte | Signification | Calcul |
|---|---|---|
| Pull requests | PR créées sur la période, avec leur situation actuelle | Total = fusionnées + fermées + en cours |
| Ouvertes en ce moment | PR en attente aujourd'hui | Toutes les PR ouvertes, sans filtre de période |
| Temps de cycle | Temps pour livrer une PR | Médiane (fusion − création) |
| Avant la 1re revue | Temps d'attente avant un premier retour | Médiane (première revue − création) |
| Revue → fusion | Temps entre le premier retour et la fusion | Médiane (fusion − première revue) |
| Fusionnées sans revue | Part du code entré sans relecture | PR fusionnées sans revue ÷ PR fusionnées |
| Taille des PR | Grosseur habituelle d'une PR | Médiane des lignes modifiées. S ≤ 50, M ≤ 200, L ≤ 500, XL au-delà |
| Fermées sans fusion | Travail abandonné ou refusé | PR fermées sur la période sans être fusionnées |

Les PR de Dependabot sont comptées, comme sur GitHub. Exemple : 14 PR = 9 fusionnées + 5 fermées + 0 en cours.

## 6. CI, tickets, releases et branches

| Carte | Signification | Calcul |
|---|---|---|
| Taux de succès CI | Fiabilité du pipeline | Succès ÷ (succès + échecs). Les exécutions annulées ou ignorées sont exclues |
| Durée médiane CI | Attente avant de connaître le résultat | Médiane (fin − début) |
| Tickets fermés | Tickets résolus sur la période | Tickets dont la date de fermeture est dans la période |
| Délai de résolution | Temps pour résoudre un ticket | Médiane (fermeture − création) |
| Bugs ouverts | Bugs restants aujourd'hui | Tickets ouverts avec le label « bug » |
| Releases | Versions publiées | Nombre, et médiane des intervalles entre deux versions |
| Branches | Branches du dépôt et branches oubliées | Inactive = dernier commit de plus de 30 jours avant la fin de la période |

## 7. Graphiques

| Graphique | Lecture |
|---|---|
| Commits par semaine | Une barre par semaine (du lundi au dimanche, UTC), semaines vides comprises |
| Lignes ajoutées et supprimées | Même découpage, sans les commits de fusion |
| Quand l'équipe commit | Jour × heure, dans votre heure locale. Plus foncé = plus de commits |
| Répartition par contributeur | Commits et part de chaque auteur |

## 8. Si un chiffre semble faux

1. Regarder la date de la dernière synchronisation, puis cliquer sur « Resynchroniser ».
2. Vérifier la période : la page s'ouvre sur **30 jours**, alors que GitHub affiche tout l'historique. Choisir « Tout » pour comparer.
3. Comparer avec Git :

```powershell
git fetch origin
git rev-list --count origin/main
```

4. Une synchronisation « partielle » signifie qu'un quota ou une erreur a interrompu la collecte. Sans jeton, GitHub n'accepte que 60 requêtes par heure.

## 9. Métriques DORA

Les raisons de chaque choix sont dans la [conception](07-conception-dora.md). Pour apprendre chaque métrique avec des exemples et son code : [guide PDF](09-guide-dora.pdf) (en anglais).

### D'où viennent les chiffres

```text
GET /metrics/dora → DoraMetricsService → source ? → formules → niveau et badge → DoraCard
```

| Rôle | Fichier |
|---|---|
| Lire la base, choisir la source, cache de 5 minutes | `backend/src/FlowLens.Infrastructure/Metrics/DoraMetricsService.cs` |
| Retrouver les commits d'un déploiement | `backend/src/FlowLens.Application/Metrics/CommitHistory.cs` |
| Formules et minimums | `backend/src/FlowLens.Application/Metrics/DoraFormulas.cs` |
| Niveaux (seuils modifiables dans `appsettings.json`, section `Dora`) | `backend/src/FlowLens.Application/Metrics/DoraLevels.cs` |
| Textes, badges et cartes | `frontend/src/features/projects/doraMetrics.ts`, `DoraCard.tsx`, `ProjectDora.tsx` |

### La source

La première qui existe dans tout l'historique : déploiements réussis en production, puis releases, puis pipelines réussis nommés « deploy » ou « release ». Un déploiement `inactive` sur GitHub est un succès remplacé par une version plus récente : il compte.

### Le badge

| Badge | Sens |
|---|---|
| DIRECT | calculé sur de vrais déploiements |
| PROXY | estimation à partir d'autre chose (releases, pipelines, pull requests) |
| INSUFFISANT | des données existent, mais moins que le minimum |
| INDISPONIBLE | rien à mesurer ; la carte affiche « N/A » et le motif, jamais 0 |

### Les 5 métriques

| Carte | DIRECT | PROXY | Minimum | Fonction |
|---|---|---|---|---|
| Fréquence de déploiement | déploiements réussis ÷ semaines | releases ou pipelines ÷ semaines | 1 | `PerWeek` |
| Délai de livraison | médiane (déploiement − écriture du commit) | médiane (fusion − premier commit) des PR | 3 commits ou PR | `CommitHistory.LeadTimes` |
| Taux d'échec | échecs ÷ déploiements terminés | échecs ÷ pipelines terminés | 5 | `Succeeded`, `FailureRate` |
| Temps de rétablissement | médiane (succès suivant − premier échec) | idem sur les pipelines | 3 incidents | `RecoveryHours` |
| Taux de reprise | — | PR « revert », « hotfix » ou « fix! » ÷ PR fusionnées | 5 | `IsRework` |

- La fréquence n'est pas divisée par le temps d'avant le premier commit. En dessous d'un déploiement par semaine, la carte l'affiche par mois.
- Le premier déploiement sert de point de départ au délai de livraison : sinon, tout le passé du projet y entrerait.
- Si la carte affiche « Relancez une analyse », les parents des commits ne sont pas encore enregistrés : cliquer sur « Resynchroniser ».

### Exemple : pourquoi suivre l'historique Git

Le commit A est écrit lundi sur une branche. Un déploiement a lieu mardi, puis la branche est fusionnée et déployée mercredi. Par les dates, A serait dans le déploiement de mardi (1 jour, faux). En remontant les parents depuis la version de mercredi, A est dans le déploiement de mercredi : 2 jours.
