# FlowLens — Conception de l'étape 3.1 : métriques DORA

> Statut : **validé** par l'utilisateur le 23/12/2026. Ce document dit *quoi* construire et *pourquoi* ; le plan est dans [`08-plan-dora.md`](08-plan-dora.md).
> Références : cahier des charges, sections 10.3 à 10.5 ; dossier technique, section 8.

## 1. But

Afficher, sur la page d'un projet, les 5 métriques DORA. Chacune montre sa valeur, son niveau (Elite, High, Medium, Low) et un badge qui dit si le chiffre est fiable. Chaque chiffre doit pouvoir être expliqué et défendu à la soutenance.

**Dans l'étape** : le calcul, l'API, les 5 cartes, deux valeurs sur les cartes de « Mes projets », les tests, le guide des indicateurs.

**Hors de l'étape** : courbes DORA dans le temps, comparaison de projets, lien entre un ticket « bug » et un déploiement, webhooks (3.2).

**À ne jamais faire** : afficher 0 quand on ne sait pas, ou présenter une approximation comme une mesure exacte.

## 2. Ce que l'utilisateur voit

Section « Performance DORA » au-dessus de « Activité ». Le sélecteur de période passe en haut et commande les deux sections.

```text
┌ Fréquence de déploiement ┐  ┌ Délai de livraison ──────┐  ┌ Taux d'échec ────────────┐
│ DIRECT                   │  │ DIRECT                   │  │ INSUFFISANT              │
│ 1,4 / semaine            │  │ 6 h                      │  │ Données insuffisantes    │
│ High                 (i) │  │ Elite                (i) │  │ 2 / 5 déploiements   (i) │
└──────────────────────────┘  └──────────────────────────┘  └──────────────────────────┘
┌ Temps de rétablissement ─┐  ┌ Taux de reprise ─────────┐
│ N/A                      │  │ PROXY                    │
│ Aucun échec              │  │ 0 %                  (i) │
└──────────────────────────┘  └──────────────────────────┘
```

- (i) ouvre une infobulle : formule et limites (EF-41), utilisable aussi au clavier.
- Badge vert = DIRECT, bleu = PROXY. Le texte est toujours écrit : la couleur seule ne suffit pas.
- « Mes projets » : fréquence de déploiement et délai de livraison des 30 derniers jours sur chaque carte déjà analysée.

*(Les valeurs du dessin sont des exemples.)*

## 3. Choix de la source de déploiement

On prend la première source qui existe :

1. **Déploiements** réussis vers un environnement de production → DIRECT ;
2. **Releases** publiées, sans les pré-versions → PROXY ;
3. **Pipelines** réussis dont le nom contient « deploy » ou « release », sur la branche par défaut → PROXY ;
4. sinon → UNAVAILABLE.

Le choix se fait sur **tout l'historique**, pas sur la période : changer la période ne change jamais la méthode.

**Production** : l'environnement s'appelle « production » ou « prod », ou commence par l'un de ces mots suivi d'un séparateur (« production/web »). La casse est ignorée.

**État d'un déploiement**

| État reçu | Compté comme |
|---|---|
| `success`, `inactive` | réussi |
| `failure`, `failed`, `error` | en échec |
| autres (`in_progress`, `queued`, `canceled`…) | ignoré : pas terminé ou annulé |

`inactive` veut dire « remplacé par une version plus récente ». Constaté sur notre dépôt le 23/12 : le premier déploiement est passé de `success` à `inactive` deux secondes après la réussite du second. Sans cette règle, seul le dernier déploiement compterait.

## 4. Les 5 métriques

| Métrique | DIRECT | PROXY | Minimum |
|---|---|---|---|
| Fréquence de déploiement | déploiements réussis ÷ semaines | releases ou pipelines de la source ÷ semaines | 1 |
| Délai de livraison | médiane (déploiement − écriture du commit) | médiane (fusion − premier commit) des PR fusionnées sur la branche par défaut | 3 |
| Taux d'échec | déploiements en échec ÷ déploiements terminés | pipelines en échec ÷ (réussis + en échec), branche par défaut | 5 |
| Temps de rétablissement | médiane (réussite suivante − échec), même environnement | idem, même workflow, branche par défaut | 3 |
| Taux de reprise | — | PR « revert », « hotfix » ou « fix! » (titre ou branche) ÷ PR fusionnées | 5 |

Les 4 premières utilisent la colonne DIRECT si la source est « déploiements », sinon la colonne PROXY.

**Précisions**

- **Semaines** : du début de la période à sa fin, sans remonter avant le premier commit du dépôt ni dépasser maintenant, avec un minimum d'un jour. Un projet de 10 jours n'est donc pas divisé par 30 jours.
- **Premier déploiement** : il sert de point de départ et ne compte pas dans le délai de livraison, sinon tout le passé du projet y entrerait.
- **Commits de fusion** : exclus du délai de livraison, car ils n'apportent pas de changement eux-mêmes.
- **Échecs à la suite** : une série d'échecs avant une réussite est un seul incident, mesuré depuis le premier échec. Un incident non résolu n'entre pas dans la médiane.
- **Aucun échec** : le temps de rétablissement affiche N/A, « Aucun échec sur la période ».
- **Taux de reprise** : toujours PROXY, car rien n'indique qu'un déploiement est un correctif urgent. Pas de niveau, le cahier des charges n'en définit pas.

## 5. Quels commits sont dans un déploiement ?

GitHub donne la version déployée, pas la liste de ses commits.

| Approche | Avantage | Inconvénient |
|---|---|---|
| A. Comparer les dates | aucune migration | faux quand une branche ancienne est fusionnée tard |
| **B. Suivre l'historique Git (retenue)** | exact, aucune requête de plus | une colonne à ajouter |
| C. Demander la comparaison à GitHub | exact | une requête par déploiement, consomme le quota |

**Choix de l'utilisateur, 23/12/2026 : B.** Nous travaillons avec des branches, donc A serait souvent fausse.

Exemple : le commit A est écrit lundi, le déploiement 1 a lieu mardi, la branche est fusionnée puis déployée mercredi (déploiement 2). Par dates, A serait dans le déploiement 1 : 1 jour, faux. Par l'historique, A est dans le déploiement 2 : 2 jours, exact.

**Méthode** : prendre les déploiements réussis du plus ancien au plus récent. Pour chacun, partir du commit déployé et remonter de parent en parent, en s'arrêtant aux commits déjà vus. Les commits nouvellement trouvés appartiennent à ce déploiement. Les déploiements d'avant la période sont parcourus aussi, sans être comptés.

**Donnée ajoutée** : `Commit.ParentShas`, vide tant qu'elle est inconnue. GitHub et GitLab l'envoient déjà avec la liste des commits, relue en entier à chaque synchronisation : les commits déjà en base se complètent donc à la **synchronisation suivante**. Avant cela, le délai de livraison affiche « Relancez une analyse ».

## 6. Niveaux

| Métrique | Elite | High | Medium | Low |
|---|---|---|---|---|
| Fréquence | plus de 7 / semaine | au moins 1 / semaine | au moins 1 / mois (30 j) | moins |
| Délai de livraison | moins de 24 h | jusqu'à 7 j | jusqu'à 30 j | plus |
| Taux d'échec | jusqu'à 5 % | jusqu'à 10 % | jusqu'à 15 % | plus |
| Rétablissement | moins de 1 h | moins de 24 h | jusqu'à 7 j | plus |

Ces seuils sont dans la section `Dora` de `appsettings.json`. Les minimums de RG-14 (3 et 5) restent dans le code : ce sont des règles de gestion.

## 7. API

`GET /api/v1/projects/{id}/metrics/dora?from&to`, avec les mêmes règles que `/metrics/activity` : 400 si la période est invalide, 404 pour le projet d'un autre utilisateur.

La réponse suit le dossier technique, section 8.4 : la source, puis pour chaque métrique `key`, `value`, `unit`, `basis`, `level`, `events`, `reason`. S'y ajoute `required`, le minimum attendu, pour écrire « 2 / 5 ». Le champ `p90` de l'exemple n'est pas repris : aucun écran ne l'affiche.

**Cache de 5 minutes**, en mémoire (un seul serveur)

- La clé contient le dépôt, la date de dernière synchronisation et la période. Une synchronisation terminée change la clé, donc l'ancien résultat n'est plus jamais servi.
- Le site envoie l'heure exacte, différente à chaque demande. La période est donc élargie aux 5 minutes rondes, sinon le cache ne servirait jamais.
- L'accès au projet est vérifié **avant** de lire le cache.

## 8. Organisation du code

| Partie | Rôle |
|---|---|
| `Application/Metrics` | contrat de réponse et formules pures `DoraFormulas`, sans base de données |
| `Infrastructure/Metrics` | service DORA séparé de `MetricsService` : lit la base, choisit la source, appelle les formules, gère le cache |
| `Domain/Activity/Commit`, fournisseurs, `SyncOrchestrator` | `ParentShas` et sa migration |
| `MetricsController` | la nouvelle route |
| `frontend/src/features/projects` | cartes DORA, sélecteur de période partagé, valeurs sur `ProjectCard` |

Aucun paquet NuGet ou npm à ajouter.

## 9. Tests

- **Formules** : chaque métrique, chaque limite de niveau, juste sous et juste au seuil (2 et 3, 4 et 5).
- **Historique** : branche ancienne fusionnée tard, premier déploiement, retour à une ancienne version, version inconnue, parents absents.
- **États** : `inactive` compté comme réussi, `in_progress` ignoré, échecs à la suite, aucun échec.
- **Source** : chacune des 4, et le même choix quelle que soit la période.
- **API** : dépôt vide, projet d'un autre utilisateur, période invalide, résultat à jour après une synchronisation.
- **Synchronisation** : parents enregistrés pour GitHub et GitLab, anciens commits complétés.
- **Site** : valeur, « Données insuffisantes », N/A avec motif.

L'étape est terminée quand les tests passent et que les chiffres de notre propre dépôt ont été recomptés à la main.

## 10. Limites connues

- **Peu de données au début** : notre dépôt a 2 déploiements au 23/12. Chaque fusion sur `main` en ajoute un.
- **Date du déploiement** : on utilise sa création, pas sa réussite. L'écart était de 17 s et 97 s sur nos deux déploiements.
- **Squash** : si une PR est fusionnée en un seul commit, la date d'origine est perdue et le délai paraît plus court.
- **Incidents** : une panne découverte après un déploiement réussi n'est pas comptée comme un échec.
