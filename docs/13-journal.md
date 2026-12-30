# FlowLens — Journal

> Décisions et comptes rendus de session, dans l'ordre. On ajoute à la fin, on n'efface rien.
> Jusqu'au 30/12/2026, ce journal était à la fin de [`03-etapes-de-realisation.md`](03-etapes-de-realisation.md). Les anciens numéros d'étape cités ici (par exemple « 3.1 DORA ») sont ceux de l'époque : DORA est maintenant la phase 4, la mise en ligne la phase 3, Terraform la phase 5.
> Les guides PDF cités ne sont plus dans le dépôt : ils restent sur le PC.

## Journal des décisions

| Date | Décision |
|---|---|
| 12/12/2026 | Pile : ASP.NET Core (C#) + React + PostgreSQL (option A). |
| 12/12/2026 | Dépôts publics et privés, plusieurs fournisseurs par utilisateur. |
| 12/12/2026 | Synchronisation par webhooks + resynchronisation manuelle et nocturne. |
| 12/12/2026 | CI/CD avec GitHub Actions, sans Docker Compose (consigne de l'encadrant). |
| 13/12/2026 | Socle DevSecOps (Dependabot, Gitleaks, CodeQL, SonarQube Cloud, Trivy) intégré au MVP pour le 26/12. |
| 13/12/2026 | Documents rédigés en français. |
| 13/12/2026 | Un seul type de compte : l'inscription demande à la fois les informations personnelles et celles de l'entreprise. |
| 13/12/2026 | L'utilisateur crée des projets (nom) et colle le lien du dépôt ; fournisseur et visibilité détectés automatiquement ; jeton demandé seulement si privé. Un dépôt par projet au MVP. |
| 13/12/2026 | Invitations et partage par entreprise supprimés. |
| 13/12/2026 | Produit renommé **FlowLens** (dépôt `flowlens`). |
| 13/12/2026 | Frontend : React 19 + TypeScript 7 + Vite 8 (versions actuelles du modèle Vite) ; linter oxlint au lieu d'ESLint (typescript-eslint incompatible avec TS 7) ; FluentAssertions 7.x (licence Apache 2.0, la v8 est sous licence commerciale). |
| 13/12/2026 | `System.Text.Json` 11.0.1 référencé directement dans l'API : corrige une vulnérabilité connue apportée par Serilog. Fins de ligne LF forcées (`.gitattributes`) pour que Windows et la CI Linux soient d'accord. |
| 13/12/2026 | MVP : GitHub, GitLab, Bitbucket Cloud, GitLab auto-hébergé, GitHub Enterprise Server. Bonus : Azure DevOps, Bitbucket Data Center, Gitea. |
| 16/12/2026 | Calcul des KPI en mémoire sur les lignes de la période (après filtre par dépôt) plutôt qu'en SQL : plus simple, testable avec la base InMemory, assez rapide pour le MVP. |
| 16/12/2026 | Médianes plutôt que moyennes pour les durées (temps de cycle, revue, résolution, CI) : une PR restée ouverte des mois ne fausse pas l'indicateur. Arrondi à 1 décimale, `null` sans données. |
| 16/12/2026 | Période des KPI = [from, to[ en UTC ; `to` absent = maintenant, `from` absent = tout l'historique. Paramètres du service nommés `since`/`until` (l'analyseur CA1716 refuse `to`), l'API garde `from`/`to`. |
| 16/12/2026 | Tableau de bord chargé à la demande (`React.lazy`) pour ne pas alourdir le reste du site avec Recharts. |
| 16/12/2026 | Nouvelles tentatives Polly (3, exponentielles) ajoutées aussi au client de collecte `git-provider` : elles ne couvraient que la détection du lien. |
| 16/12/2026 | Dates des phases retirées de ce fichier (planning non suivi tel quel) ; l'assistant IA local devient l'étape 0.0. |
| 22/12/2026 | La liste des commits est relue en entier à chaque synchronisation (une requête pour 100 commits) : un filtre par date manque les commits écrits avant la dernière synchronisation mais fusionnés après. |
| 22/12/2026 | Les commits de fusion comptent comme commits, mais leurs lignes valent 0 : elles sont déjà dans les commits de la branche fusionnée. |
| 22/12/2026 | Carte « Pull requests » : total créé sur la période, détaillé en fusionnées, fermées et en cours, pour que la somme corresponde au total. |
| 22/12/2026 | Ordre retenu : corrections, puis mise en ligne, puis DORA, pour découvrir tôt les problèmes d'hébergement. |
| 22/12/2026 | Hébergement gratuit : Render (conteneur), Neon (PostgreSQL), Brevo (e-mails par API web, car Render gratuit bloque SMTP). GitHub Pages écarté : fichiers statiques seulement. |
| 22/12/2026 | Une seule image pour le site et l'API : même adresse, exigée par le cookie `SameSite=Strict`, et un seul service à héberger. |
| 22/12/2026 | Clés Data Protection en base, chiffrées (AES-256-GCM) avec `DataProtection__Secret` gardé hors de la base : le disque de Render est effacé à chaque redémarrage, et une base volée ne suffit pas à lire les jetons. |
| 22/12/2026 | Migrations appliquées au démarrage du conteneur (`Database__MigrateOnStart`) : un seul serveur, donc pas de concurrence. |
| 22/12/2026 | Azure for Students remplace Render et Neon : App Service B1 (toujours actif, nécessaire aux tâches de fond) et PostgreSQL B1ms, région Germany West Central. Render et Neon restent le plan de secours. |
| 22/12/2026 | Le CD publie l'image sur GHCR et la déploie avec un profil de publication Azure. Il remplace le déploiement SSH prévu, faute de serveurs. |
| 22/12/2026 | Dépôt gardé public : aucun secret dans l'historique, et l'image reste téléchargeable sans mot de passe. |
| 23/12/2026 | Base chez Neon (Francfort) au lieu d'Azure PostgreSQL : région refusée, puis taille B1ms indisponible et capacité épuisée. Même moteur, seule la chaîne de connexion change. |
| 23/12/2026 | Site App Service en Austria East, région acceptée pour le plan B1. |
| 23/12/2026 | DORA : commits reliés aux déploiements par l'historique Git (parents), pas par les dates, fausses quand une branche ancienne est fusionnée tard. |
| 23/12/2026 | DORA : source de déploiement choisie sur tout l'historique, pour que la période ne change jamais la méthode. |
| 23/12/2026 | DORA : taux d'échec limité aux déploiements en échec ; rien ne relie un ticket « bug » à un déploiement. |
| 28/12/2026 | Terraform et trois environnements (test, pré-production, production) acceptés, sur un seul plan B1 partagé : pas de coût en plus. Remplace « un seul site, pas de `staging` ». |

---

## Journal des sessions

### 2026-12-20 19:51 UTC — 2.5 KPI d'activité, guides d'explication et nettoyage des docs

**Ce qui a été fait**
- 2.5 KPI d'activité terminée et fusionnée dans `main` (PR #14, branche `feat/2-5-kpi`) :
  - `Application/Metrics` : contrats `ActivityMetricsResponse`, `TimeseriesResponse`, `IMetricsService`, `MetricsErrors.InvalidPeriod` ; formules pures `ActivityFormulas` (médiane, bus factor, part du plus actif, taille S/M/L/XL, début de semaine UTC).
  - `Infrastructure/Metrics/MetricsService` : KPI commits, contributeurs, PR/MR, branches, CI, tickets, releases ; série hebdomadaire avec semaines vides.
  - `Api/Controllers/MetricsController` : `GET /api/v1/projects/{id}/metrics/activity` et `/metrics/timeseries` (`from`/`to`), 400 `invalid-period`, 404 pour le projet d'un autre utilisateur.
  - Frontend : `metricsApi.ts`, `PeriodPicker`, `KpiCard`, `ActivityCharts` (Recharts + carte jour × heure), `ProjectActivity`, intégré à `ProjectPage`.
  - Tests : 118 unitaires (26 nouveaux), 68 d'intégration (8 nouveaux), 43 frontend ; lint, format et build verts.
- Correctif : le client HTTP de collecte (`git-provider`) n'avait pas de nouvelles tentatives Polly ; ajoutées (`DependencyInjection.cs`).
- Docs : dates des phases retirées de ce fichier, étape 0.0 « Assistant IA local » en tête ; mentions d'assistant IA retirées du README et de la memory bank.
- Documents d'explication produits hors dépôt : « FlowLens, Phase 0 to Phase 2 explained » (étapes, technologies, fonctions) et le PDF « FlowLens Engineering Guide » (configuration, gestion des erreurs, sessions et concurrence, quotas des fournisseurs, origine de chaque chiffre du tableau de bord).
- Analyse d'une tentative avec Cline (LLM local) : boucle sur le build car chaque commande repart de la racine du dépôt (`cd` perdu) et `&&` n'existe pas dans PowerShell 5.1.

**Décisions et raisons** : voir les lignes du 16/12/2026 dans le journal des décisions ci-dessus.

**Fichiers modifiés** : `backend/src/FlowLens.Application/Metrics/*`, `backend/src/FlowLens.Infrastructure/Metrics/MetricsService.cs`, `backend/src/FlowLens.Infrastructure/DependencyInjection.cs`, `backend/src/FlowLens.Api/Controllers/MetricsController.cs`, `backend/tests/FlowLens.UnitTests/Metrics/ActivityFormulasTests.cs`, `backend/tests/FlowLens.IntegrationTests/Metrics/MetricsTests.cs`, `frontend/src/api/types.ts`, `frontend/src/features/projects/{metricsApi.ts, PeriodPicker.tsx, KpiCard.tsx, ActivityCharts.tsx, ProjectActivity.tsx, ProjectPage.tsx}` et leurs tests, `docs/03-etapes-de-realisation.md`, `README.md`, `memory-bank/activeContext.md`, `memory-bank/progress.md`.

**Tâche en cours** : question ouverte sur deux inscriptions simultanées avec le même e-mail. Un seul compte est créé (index unique sur `NormalizedUserName`), mais la seconde requête reçoit une erreur 500 au lieu de la réponse neutre « vérifiez votre boîte mail ». Correctif proposé, en attente de l'accord de l'utilisateur.

**Prochaines étapes**
- Sur accord : intercepter l'erreur d'unicité dans `AuthService.RegisterAsync` et renvoyer la réponse neutre, avec un test de deux inscriptions simultanées.
- 2.6 Préparation de la séance 2 : répétition de la démonstration sur un vrai dépôt, tag `v0.2.0`.
- Restes : `PUT /credentials`, page « Mes jetons d'accès », onglets PR/MR, CI/CD, Tickets du tableau de bord ; réglages GitHub de la Phase 0 ; répétition de la démo et tag `v0.1.0` de la Phase 1.

### 2026-12-22 15:28 — Corrections des indicateurs et guide

**Ce qui a été fait** (branche `fix/stats-accuracy`)
- Commits manquants : liste complète relue à chaque synchronisation (GitHub et GitLab).
- Lignes comptées deux fois : commits de fusion reconnus (`Commit.IsMerge`), lignes à 0 ; les lignes déjà en base sont corrigées à la synchronisation suivante.
- Carte « Pull requests » : total et détail cohérents ; « tickets ouverts » devient « tickets créés ».
- Branches GitHub : date du dernier commit lue seulement quand la branche a bougé (`Branch.LastCommitSha`) ; le nombre de branches inactives n'est plus toujours 0.
- Carte jour × heure dans le fuseau du navigateur (paramètre `timeZone`).
- Inscriptions simultanées avec le même e-mail : réponse neutre au lieu d'une erreur 500.
- Migration `AddMergeCommitsAndBranchTips`, nouveau guide `docs/05-indicateurs.md`.

**Vérifications** : 118 tests unitaires, 76 d'intégration (8 nouveaux), 43 frontend ; format, lint et build verts. Sur une base PostgreSQL temporaire reproduisant l'ancien état de notre dépôt : 39 → 45 commits, 52 086 → 28 751 lignes ajoutées (identique à Git) ; 24 inscriptions simultanées sur 8 e-mails → 8 comptes, aucune erreur. La collecte des PR et des branches en réel n'a pas pu finir (quota GitHub sans jeton) : couverte par les tests seulement.

**Prochaines étapes** : appliquer la migration en local, resynchroniser et relire, fusionner, puis préparer la mise en ligne.

### 2026-12-22 16:00 — Préparation de la mise en ligne

**Ce qui a été fait** (branche `feat/deployment`)
- PR #21 (corrections des indicateurs) fusionnée, contrôles verts sur `main`.
- `Dockerfile` en 3 étapes et `.dockerignore` ; l'API sert le site et renvoie `index.html` pour les pages React.
- `DatabaseKeyRepository`, `KeyRingCipher`, migration `AddDataProtectionKeys` ; démarrage refusé en production sans emplacement pour les clés.
- `BrevoEmailSender`, utilisé dès que `Brevo__ApiKey` est défini ; Mailpit reste utilisé en local.
- En-têtes du proxy (`ReverseProxy__Enabled`), adresse publique lue dans `RENDER_EXTERNAL_URL`.
- Guide `docs/06-deploiement.md`.

**Vérifications** : 122 tests unitaires (4 nouveaux), 76 d'intégration. Image testée avec PostgreSQL 16 : site, API, 404 des routes inconnues, inscription, connexion ; un lien de confirmation créé avant un redémarrage fonctionne dans un nouveau conteneur ; utilisateur non-root, environ 90 Mo de mémoire. Non testé : Render, Neon et Brevo réels.

**Prochaines étapes** : fusionner, suivre le guide, vérifier le site en ligne, puis 3.1 Métriques DORA.

### 2026-12-22 17:40 — Passage à Azure

**Ce qui a été fait** (branche `feat/azure-deployment`)
- PR #22 (préparation de la mise en ligne) fusionnée.
- `cd.yml` : après un CI vert sur `main`, construit l'image, la démarre avec une base vide, la publie sur GHCR, la déploie sur Azure et vérifie que la nouvelle version est en ligne.
- `/version.txt` indique le commit en ligne. Dependabot surveille aussi le `Dockerfile`.
- `docs/06-deploiement.md` réécrit pour Azure.

**Vérifications** : `cd.yml` contrôlé avec actionlint. Image testée avec les réglages prévus pour Azure : démarrage, version, limite de connexions par visiteur derrière un proxy, 6 connexions à la base. Historique Git : aucun jeton ni clé trouvé. Non testé : le CD sur GitHub et les services Azure réels. Le scan Trivy du CD reste à faire (phase 4).

**Prochaines étapes** : fusionner, suivre le guide, vérifier le site en ligne, puis 3.1 Métriques DORA.

### 2026-12-22 17:53 — Fusion d'Azure et passage à une nouvelle session

**Ce qui a été fait** (branche `docs/session-handoff`)
- PR #23 fusionnée. Premier CD sur `main` : job `image` réussi, job `deploy` ignoré comme prévu.
- Image GHCR vérifiée : téléchargeable sans mot de passe.
- `memory-bank/activeContext.md` réorganisé : section « Reprendre ici » pour démarrer une nouvelle session.
- PR Dependabot examinées : 20, 24, 25 et 27 à ne pas fusionner.

**Prochaines étapes** : créer les services Azure et Brevo avec le guide, vérifier le site en ligne, puis 3.1 Métriques DORA.

### 2026-12-22 23:10 — Mise en ligne Azure : alerte de budget

**Ce qui a été fait** : section 2 du guide. Budget mensuel `flowlens` de 20 créé dans Azure par l'utilisateur, avec alertes à 50 % et 90 % (selon sa confirmation).

**Prochaine étape** : section 4, serveur PostgreSQL.

### 2026-12-23 01:36 — FlowLens est en ligne

**Ce qui a été fait** (branche `docs/azure-online`)
- Base PostgreSQL : échec sur Azure (région refusée, `SkuNotAvailable`, `RegionalAllocationFailed`), créée chez Neon à la place.
- Brevo : expéditeur vérifié et clé API. Jeton GitHub en lecture seule et deux secrets générés.
- Site `flowlens-og` : App Service B1, Austria East, 13,87 $ par mois affichés. Neuf réglages saisis par l'utilisateur.
- GitHub relié à Azure (profil de publication, deux variables), CD lancé à la main.
- Guide `06-deploiement.md` corrigé avec ce qui a réellement été fait.

**Vérifications** : CD vert, jobs `image` et `deploy` ; `/health` répond `Healthy` ; `/version.txt` donne `dca641f`, le dernier commit de `main`. Selon l'utilisateur : inscription réussie, e-mail reçu dans les indésirables, analyse de notre dépôt terminée. Les 59 commits affichés sur 30 jours correspondent à Git ; les autres indicateurs n'ont pas été recomptés.

**À surveiller**
- « GitHub ne répond pas » une fois, puis réussite au second essai. Cause non confirmée. Piste : le client de détection (`DependencyInjection.cs`) a un délai global plus court que celui d'une tentative Polly, donc une première réponse lente échoue sans nouvel essai. Lire **Log stream** si cela revient.
- E-mails dans les indésirables : confirmer le compte de démonstration avant le 26/12.
- Consommation du plan gratuit de Neon et coût réel dans Azure.

**Prochaine étape** : 3.1 Métriques DORA, sur une nouvelle branche.

### 2026-12-23 02:02 — 3.1 Métriques DORA : conception

**Ce qui a été fait** (branche `feat/3-1-dora`)
- Document de conception `docs/07-conception-dora.md`, à valider par l'utilisateur. Aucun code écrit.
- Choix de l'utilisateur : relier les commits aux déploiements par l'historique Git (parents des commits), pas par les dates.

**Constat** : notre dépôt a 2 déploiements `production` sur GitHub. Le premier est passé de `success` à `inactive` après la réussite du second : `inactive` doit donc compter comme une réussite.

**Prochaines étapes** : validation, plan détaillé, puis code. Après l'étape, l'utilisateur demandera un PDF qui explique chaque métrique et son code.

### 2026-12-23 02:10 — 3.1 Métriques DORA : plan

**Ce qui a été fait** (branche `feat/3-1-dora`)
- Conception validée par l'utilisateur et enregistrée (commit `8c35a4d`).
- Plan en 7 tâches, `docs/08-plan-dora.md`, à valider. Aucun code écrit.

**Constat** : les indicateurs de la page ne se rechargent pas seuls à la fin d'une analyse ; corrigé dans la tâche 5 du plan.

**Prochaine étape** : validation du plan, puis tâches 1 à 7.

### 2026-12-23 13:29 — 3.1 Métriques DORA : tâches 1 à 4 (backend)

**Ce qui a été fait** (branche `feat/3-1-dora`)
- Parents des commits enregistrés (migration `AddCommitParents`), commits de chaque déploiement retrouvés (`CommitHistory`), formules et niveaux (`DoraFormulas`, `DoraLevels`).
- `DoraMetricsService` et `GET /projects/{id}/metrics/dora` : choix de la source, motifs, cache de 5 minutes.

**Vérifications** : 198 tests unitaires et 97 d'intégration, format vert. Migration pas encore appliquée à une vraie base PostgreSQL.

**Prochaines étapes** : relecture et commit de la tâche 4 par l'utilisateur, puis cartes du site (tâches 5 et 6), vérification et documentation (tâche 7).

### 2026-12-23 13:54 — 3.1 Métriques DORA : tâche 5 (cartes du site)

**Ce qui a été fait** (branche `feat/3-1-dora`)
- Section « Performance DORA » sur la page du projet : 5 cartes, badge de fiabilité, infobulle de formule (`DoraCard`, `ProjectDora`, `doraMetrics.ts`).
- `ProjectDashboard` : une seule période pour DORA et Activité. Les indicateurs se rechargent à la fin d'une analyse.

**Vérifications** : 57 tests du site, lint, format et build verts. Migration `AddCommitParents` appliquée sur une base PostgreSQL temporaire. Page regardée sur grand écran et mobile avec les vrais commits, PR et déploiements de notre dépôt : 1,3 déploiement par semaine (2 en 10,38 jours) et 0 % de reprise (0 sur 13 PR), identiques au calcul à la main.

**Constat** : sur mobile, l'en-tête du site dépasse l'écran de 7 px ; déjà présent avant cette étape, non corrigé.

**Prochaines étapes** : commit de la tâche 5 par l'utilisateur, valeurs dans « Mes projets » (tâche 6), documentation et relecture (tâche 7).

### 2026-12-23 14:09 — 3.1 Métriques DORA : tâches 6 et 7 (cartes des projets, relecture, documentation)

**Ce qui a été fait** (branche `feat/3-1-dora`)
- « Mes projets » : fréquence de déploiement et délai de livraison sur 30 jours pour chaque projet analysé (`ProjectCard`) ; « N/A » si non calculable, « — » si DORA ne se charge pas, aucune requête pour un projet jamais analysé.
- Bogue corrigé (`ProjectPage`) : à la fin d'une analyse, le suivi pouvait s'arrêter avant la lecture du nouvel état du projet, et les indicateurs restaient anciens. La page relit le projet une dernière fois ; le test échouait avant la correction.
- Documentation : `05-indicateurs.md` (section DORA), `02-projet-detaille.md` (service et exemple de réponse), décisions, état d'avancement, `memory-bank`.

**Vérifications** : 198 tests unitaires, 97 d'intégration, 61 du site ; lint, formats et builds verts. Carte « Mes projets » regardée dans le navigateur (ordinateur et taille mobile) avec les données de notre dépôt : 1,3 / semaine, « Données insuffisantes ». Relecture faite par l'auteur du code, pas par une autre personne.

**Prochaines étapes** : commits des tâches 6 et 7 par l'utilisateur, push, PR, puis « Resynchroniser » une fois par projet en ligne ; ensuite PDF des métriques DORA, puis 3.2.

### 2026-12-23 14:43 — Guide PDF des métriques DORA et nettoyage des documents

**Ce qui a été fait**
- `09-guide-dora.pdf` (en anglais) : chaque métrique avec un exemple chiffré, la comparaison de deux méthodes, le code réel et ses limites, puis les questions probables du jury.
- `02-projet-detaille.md` : déploiement, CI/CD, configuration et arborescence décrivent ce qui existe (Azure App Service, une seule image) au lieu du serveur Nginx/SSH prévu. Commandes locales gardées dans le README seulement.
- Cases en retard cochées après vérification (règles de `main` lues sur GitHub), `deploy.sh` abandonné, README du site réécrit, oxlint à la place d'ESLint dans les guides.
- `phase-0-recap.md` supprimé : ses deux informations uniques (`System.Text.Json`, fins de ligne LF) sont dans le journal des décisions. Le fichier reste lisible dans l'historique Git.

**Vérifications** : extraits de code copiés des fichiers par un script, pages du PDF regardées, liens internes des documents contrôlés. Délai de livraison de notre dépôt calculé avec Git : médiane de 0,9 h sur 11 commits ; à comparer avec le site après « Resynchroniser ».

**Prochaines étapes** : commit et PR (branche `docs/dora-guide`), puis 3.2 Webhooks.

### 2026-12-25 01:38 — Terraform et trois environnements : plan proposé

**Demande de l'encadrant** : ajouter Terraform et trois environnements (test, pré-production, production).

**Ce qui a été fait** : plan écrit dans [`10-plan-terraform.md`](10-plan-terraform.md) (cinq étapes, coûts, risques, retour en arrière). Rien n'est installé, créé ni modifié en ligne.

**Constat** : l'offre gratuite de Neon couvre environ 400 heures d'activité par mois à la taille minimale. Consommation réelle de la base en ligne à vérifier dans **Usage**.

**Prochaines étapes** : accord sur le plan (un plan B1 partagé ou trois, date de début), puis étape 1.

### 2026-12-27 02:36 — 3.3 Bitbucket Cloud : étude de faisabilité (aucun code)

**Question** : quelle difficulté pour ajouter Bitbucket avec les mêmes règles que GitHub et GitLab ?

**Constat** : difficulté moyenne. Déjà en place : lien reconnu, détection public/privé, badge, guide de jeton. Manque : `BitbucketProvider`. Les formules des indicateurs ne changent pas.

**Vérifié sur l'API réelle (dépôts publics d'Atlassian)**
- Tickets : API supprimée par Atlassian (réponse 410). `GetIssuesAsync` doit rendre une liste vide sans appel ; retirer « Issues » du guide de jeton.
- Page suivante : dans le corps JSON (`next`), pas dans un en-tête ; petite adaptation de `GitProviderBase`.
- PR : pas de date de fusion dans la liste ; elle est dans `/activity`, avec les approbations.
- Lignes modifiées : un appel `diffstat` par commit.
- Déploiements : aucun filtre par date documenté. Aucun exemple réel trouvé : à essayer sur un dépôt à nous.

**Point à régler** : sans jeton, 60 requêtes par heure. Les commits sont enregistrés par lots de 100, donc un dépôt de plus de 60 commits environ ne finirait jamais. Solution proposée : un jeton de plateforme, comme pour GitHub.

**Prochaines étapes** : choisir l'ordre entre Terraform (plan en attente d'accord) et Bitbucket.

### 2026-12-27 02:44 — Messages du site : courriers indésirables et Bitbucket

**Ce qui a été fait**
- Page « Vérifiez votre boîte mail » : encadré qui demande de regarder dans les courriers indésirables (spam).
- Accueil : GitHub et GitLab affichés comme disponibles, Bitbucket avec l'étiquette « Bientôt disponible ». Même correction dans « Mes projets » quand la liste est vide.
- Documents en attente enregistrés sur la branche `docs/dora-guide`.

**Vérifications** : 63 tests du site verts, lint, formats et build verts ; accueil et page e-mail regardés dans le navigateur (ordinateur et mobile). Au premier passage, lancé en même temps que les autres contrôles, « reloads the metrics when an analysis ends » a échoué (test sensible au temps), puis réussi seul.

**Reste** : même rappel sur « Mot de passe oublié » ; un lien Bitbucket privé demande encore un jeton avant d'être refusé.

### 2026-12-27 02:51 — Messages du site : les deux points restants

**Ce qui a été fait**
- « Mot de passe oublié » : rappel de regarder dans les courriers indésirables après la demande du lien.
- Lien Bitbucket collé dans « Nouveau projet » : « Bitbucket sera bientôt disponible » s'affiche tout de suite, sans demander de jeton.

**Vérifications** : 66 tests du site, lint, formats et build verts. Ces deux messages sont vérifiés par les tests, pas regardés dans le navigateur.

**Prochaines étapes** : PR de `docs/dora-guide` ouverte et fusionnée par l'utilisateur, puis vérifier le site en ligne.

### 2026-12-27 02:59 — Messages du site : en ligne

[PR 31](https://github.com/aggniomar/flowlens/pull/31) fusionnée par l'utilisateur. Le site en ligne répond `Healthy`, `/version.txt` donne `3e0debf` (la fusion), et les nouveaux textes sont dans la version publiée.

### 2026-12-28 19:03 — Terraform accepté et projets de la classe

**Décidé par l'utilisateur** : commencer Terraform, avec un seul plan B1 partagé. [`10-plan-terraform.md`](10-plan-terraform.md) est à jour. Rien n'est encore installé ni créé.

**Demande de l'encadrant** : créer dans FlowLens un projet par groupe de la classe (environ 14) et analyser leurs dépôts. Ajouté en 3.5.

**Constat (lecture du code et appels aux API, aucun code modifié)**
- Pas de limite au nombre de projets. Un dépôt GitHub public ne demande aucun jeton à l'utilisateur : le jeton de plateforme donne 5 000 requêtes par heure, partagées par tous les projets. Quota atteint : reprise automatique.
- Coût GitHub : environ une requête par commit (hors fusion), trois par PR, une par déploiement, plus les listes et les branches.
- Dépôts privés : un seul jeton par site (`github.com`, `gitlab.com`). Un nouveau jeton remplace l'ancien pour tous les projets qui l'utilisent. Il faut donc un compte invité dans tous les dépôts privés, et un seul jeton qui les lit tous.
- GitLab public : `/notes` et `/deployments` répondent 401 sans jeton (essai sur `gitlab-org/cli`). D'après le code, l'analyse s'arrête alors en erreur. Pas encore reproduit dans FlowLens.
- Aucune synchronisation automatique : « Resynchroniser » projet par projet, jusqu'à 3.2.

**Prochaines étapes** : étape 1 de Terraform ; en parallèle, récupérer les liens des groupes.

### 2026-12-29 17:06 — Guide PDF Terraform : étapes 1 à 5 à faire soi-même

**Ce qui a été fait** : [`12-guide-terraform.pdf`](12-guide-terraform.pdf) (en anglais, 27 pages), demandé par l'utilisateur. Chaque petite étape a une action, le code complet et une vérification ; dépannage, retour en arrière et feuille de suivi à la fin. Liens ajoutés dans le README et dans le plan. Rien n'est installé, créé ni modifié en ligne.

**Écart avec le plan** : l'essai « image qui ne démarre pas » (étape 4) est remplacé par une adresse fausse dans l'environnement `test`, car le job `image` arrête déjà une telle image avant tout site.

**Vérifications** : syntaxe des workflows contrôlée après application sur les vrais `cd.yml` et `ci.yml` ; variables Terraform toutes déclarées et utilisées ; réglages lus dans la documentation d'azurerm 5.16 ; pages du PDF regardées. **Non exécuté** : le code Terraform et les commandes Azure (outils pas encore installés).

**Prochaine étape** : étape 1.1, commit et PR des documents en cours.

### 2026-12-29 17:35 — Terraform, étape 1.1 : documents fusionnés

**Ce qui a été fait** : [PR 34](https://github.com/aggniomar/flowlens/pull/34) fusionnée par l'utilisateur (plan accepté, projets de la classe, carte de l'architecture, guide PDF). Branche `feat/terraform-environments` créée depuis `main` à jour.

**Vérifications** : CI, Security et CD verts sur `f39a930` ; `/version.txt` donne ce commit et `/health` répond `Healthy`.

**Prochaine étape** : 1.2, installer Terraform et Azure CLI (avec accord).

### 2026-12-29 17:42 — Terraform, étape 1.2 : outils installés

**Ce qui a été fait** : Terraform 1.17.3 et Azure CLI 2.94.1 installés avec winget, avec l'accord de l'utilisateur. Passage à la prochaine session écrit dans `memory-bank/activeContext.md` (« Fin de l'étape 1 de Terraform »).

**Vérifications** : `terraform version` et `az version` répondent. `terraform fmt -check` accepte la syntaxe et la mise en forme de tout le code Terraform du guide PDF ; `validate` et `plan` restent à faire. Azure CLI n'est pas encore connecté.

**Prochaines étapes** : connexion à Azure et à Neon par l'utilisateur (1.3, 1.4), puis 1.5 à 1.7 dans une nouvelle session.

### 2026-12-29 17:52 — Terraform, étape 1.3 : connexion à Azure

**Ce qui a été fait** : Azure CLI connecté par l'utilisateur, abonnement « Azure for Students », `Enabled`. Neon connecté aussi.

**Problème résolu** : la connexion restait bloquée (`AADSTS70008`), car les serveurs Microsoft ne répondent pas en IPv6 depuis ce PC. Windows essaie maintenant IPv4 d'abord, jusqu'au prochain redémarrage. Commande dans `memory-bank/activeContext.md`.

**Constats**
- Le groupe `flowlens-rg` est en `spaincentral`, pas en `austriaeast` : à écrire tel quel dans Terraform.
- Neon : 40,06 CU-heures depuis le 23/12, environ 6 par jour. La base ne s'endort presque jamais. À ce rythme, l'offre gratuite de janvier (100) serait épuisée vers le 17.

**Prochaines étapes** : crédit Azure restant à noter (1.4), puis 1.5 à 1.7 dans une nouvelle session.

### 2026-12-29 18:00 — Terraform, étape 1 terminée

**Ce qui a été fait**
- `.gitignore` : `.terraform/`, `*.tfstate*`, `*.tfvars`, `*.tfplan`.
- Azure : service `Microsoft.Storage` activé ; groupe `flowlens-tfstate-rg` et stockage privé `flowlenstfstate5270` (Austria East), versions conservées, fichiers supprimés gardés 30 jours, conteneur `tfstate`, rôle `Storage Blob Data Contributor` pour l'utilisateur.
- `infra/versions.tf` et `infra/.terraform.lock.hcl` : azurerm 5.16.0, random 3.9.1.

**Vérifications** : `terraform init` réussi ; `terraform plan` répond `No changes`, verrou pris puis rendu ; fichiers secrets ignorés par Git ; stockage non public ; site en ligne `Healthy`. Tout le code du guide PDF passe `terraform validate` dans un dossier temporaire.

**Reste** : crédit Azure à noter ; commit (rien n'est commité depuis la PR 34).

**Prochaine étape** : étape 2, verrous puis import du site actuel.

### 2026-12-29 18:50 — Terraform, étape 2 : code écrit, import pas encore appliqué

**Ce qui a été fait**
- Étape 1 commitée (`1f0f13f`) et envoyée sur `feat/terraform-environments`. Étape 2 sur `feat/terraform-import`.
- Azure : verrous de suppression sur `flowlens-og` et sur le plan B1.
- `infra/` : module `site`, groupe, plan B1, production et trois blocs `import`. Ajout de `WEBSITES_ENABLE_APP_SERVICE_STORAGE`, absent du guide : Terraform l'aurait supprimé.
- Guide PDF privé avec captures, demandé par l'utilisateur : il reste sur le PC, son dossier est ignoré par Git.

**Vérifications** : `terraform validate` réussi. Premier `plan` sans les secrets : 3 imports, 0 ajout, 1 changement, 0 suppression. Aucun `apply` : le site n'a pas été modifié.

**Prochaine étape** : l'utilisateur copie les secrets de production, puis vrai `plan` lu ensemble.

### 2026-12-29 20:06 — Terraform, étape 2 : site actuel importé

**Ce qui a été fait**
- Secrets de production copiés par l'utilisateur dans `infra/secrets.auto.tfvars` (ignoré par Git), identiques à ceux d'Azure.
- `terraform apply`, avec l'accord de l'utilisateur : 3 importés, 0 ajouté, 1 modifié, 0 supprimé.
- Guide PDF privé complété jusqu'à 2.9.

**Problème trouvé et corrigé** : l'`apply` a réécrit l'adresse de l'image en `DOCKER|/ghcr.io/…`, avec une barre en trop. `plan` ne le montre pas, car l'image est ignorée. Valeur d'avant remise aussitôt. Cause probable, non confirmée : adresse de registre vide après l'import. À corriger avant tout nouvel `apply` qui modifie la production.

**Vérifications** : `/health` répond `Healthy` 14 fois de suite après la correction ; même version (`f39a930`) ; second `plan` : `No changes` ; secrets et verrous en place. Pas encore vérifié : une connexion sur le site.

**Prochaines étapes** : fusionner la PR de l'étape 1, puis celle de l'étape 2 ; ensuite, étape 3 (test et pré-production).

### 2026-12-29 20:21 — Terraform, étape 2 terminée

**Ce qui a été fait**
- PR 35 (étape 1) et 36 (étape 2) fusionnées par l'utilisateur ; connexion sur le site confirmée par l'utilisateur.
- Crédit Azure noté : 97 $ sur 100, expire le 22/12/2027, 2,85 $ dépensés en décembre.
- Guide PDF privé : cinq captures du portail Azure ajoutées (crédit, stockage, verrous, site, réglages). Étapes 1 et 2 complètes.

**Vérifications** : CI et Security réussis sur `9a371e2` ; adresse de l'image correcte après le redéploiement (`DOCKER|ghcr.io/…`, sans barre en trop) ; site `Healthy`.

**Prochaine étape** : étape 3, test et pré-production, quand l'utilisateur le demande. Corriger d'abord la cause du problème d'image, sur le site de test.

### 2026-12-29 23:00 — Terraform, étape 3 : code des deux sites écrit

**Ce qui a été fait** : branche locale `feat/terraform-test-preprod` ; sites `flowlens-og-test` et `flowlens-og-preprod` ajoutés dans `infra/` avec leurs clés générées. Emplacements à remplir ajoutés dans `secrets.auto.tfvars` (ignoré par Git). Version PostgreSQL de production relevée dans Neon : 16.

**Vérifications** : `terraform fmt -check` et `terraform validate` réussis. Ni `plan` ni `apply` : rien n'est créé dans Azure.

**Prochaines étapes** : l'utilisateur fusionne `docs/terraform-step-2-done`, crée les bases Neon, les clés Brevo et les jetons GitHub, remplit le fichier ; puis `plan` lu ensemble.

### 2026-12-29 23:53 — Terraform, étape 3 : test et pré-production créés

**Ce qui a été fait**
- Bases Neon, clés Brevo et jetons GitHub créés par l'utilisateur. Les deux adresses de base contenaient `-pooler` : retiré pour utiliser l'adresse directe.
- `terraform apply` : 6 ajoutés (2 sites, 4 clés générées), 0 modifié, 0 supprimé.
- Guide PDF privé complété pour l'étape 3 (onze images).

**Vérifications** : les trois sites répondent `Healthy` avec la même version (`9a371e2`) ; second `plan` : `No changes` ; adresses d'image correctes ; `App__FrontendUrl` propre à chaque site.

**Point à surveiller** : mémoire du plan B1 à 88 % avec les trois sites éveillés, contre environ 77 % avant. La limite fixée est 85 %. Nouvelle mesure après 30 minutes sans visite.

**Pas encore vérifié** : inscription, e-mail et connexion sur les deux nouveaux sites ; sommeil des bases Neon.

### 2026-12-30 00:24 — Terraform, étape 3 : mémoire et sommeil mesurés

**Mesures** (30 minutes sans visite)
- Mémoire du plan B1 : environ 77 % avec la production seule, jusqu'à 89 % après la création des deux sites, 83 % à la fin.
- Les deux nouveaux sites restent chargés (environ 81 Mo chacun) avec 0 requête, et leurs bases Neon restent actives : **elles ne s'endorment pas**, contrairement à ce que le plan prévoyait.

**Cause probable, non confirmée** : Hangfire interroge la base en continu, comme en production.

**Prochaines étapes** : décider de l'arrêt des sites hors usage ; inscription, e-mail et connexion par l'utilisateur ; ouvrir et fusionner la PR.

### 2026-12-30 00:50 — Terraform, étape 3 fusionnée et passage à l'étape 4

**Ce qui a été fait** : PR 37 fusionnée par l'utilisateur ; CI et Security réussis sur `64df6e7` ; version en ligne `64df6e7`.

**Décidé par l'utilisateur** : pas d'automatisation du sommeil. Il arrête lui-même les sites de test et de pré-production quand il a fini, et les redémarre avant de s'en servir et avant chaque fusion à partir de l'étape 4.

**Pas encore confirmé** : inscription, e-mail et connexion sur les deux nouveaux sites.

**Prochaines étapes** : étape 4 dans une nouvelle session (ordre et pièges dans `memory-bank/activeContext.md`) ; ensuite, quota Neon de production, avant le 17/01 environ.

### 2026-12-30 00:58 — Terraform, étape 4 : fichiers de la chaîne écrits

**Ce qui a été fait** (branche `ci/three-environments`, rien en ligne)
- `deploy.yml` : dépose une image sur un site, puis attend que ce commit réponde. Échoue tout de suite si une valeur manque.
- `cd.yml` : une image, puis test, pré-production et production, chacun après le précédent. Une file d'attente par site.
- `ci.yml` : contrôle les fichiers Terraform, sans accès à Azure.

**Vérifications sur le PC** : `fmt`, `init -backend=false` et `validate` réussis sur une copie propre ; ordre des jobs lu ; scripts de `deploy.yml` essayés (valeur manquante et site arrêté : échec ; production avec le bon commit : succès).

**Pas encore vérifié** : la chaîne dans GitHub Actions. Les sites de test et de pré-production sont arrêtés.

**Prochaines étapes** : commit et PR ; valeurs des trois environnements GitHub et accord sur `production` (utilisateur) ; démarrer les deux sites, supprimer les valeurs du dépôt, fusionner.

### 2026-12-30 02:03 — Terraform, étape 4 en service ; nettoyage des documents

**Ce qui a été fait**
- PR 38 fusionnée par l'utilisateur. La version `47432a6` est passée par test, pré-production, puis production.
- Fichier des étapes : seulement le travail terminé, dans l'ordre de réalisation, sans date. Journal déplacé ici sans changement. Demande de l'utilisateur.
- Cases non cochées retirées : webhooks, Bitbucket, instances auto-hébergées, projets de la classe, CodeQL, SonarQube Cloud, Trivy, tags, répétitions et bonus. Elles restent lisibles dans l'historique : `git show 47432a6:docs/03-etapes-de-realisation.md`.
- README, `02-projet-detaille.md` et `06-deploiement.md` décrivent les trois environnements et Terraform.
- Guides PDF retirés du dépôt et gardés sur le PC, avec un nouveau PDF de questions orales. Guide Terraform privé complété pour l'étape 4.

**Vérifications** : les trois `/version.txt` sont identiques et `/health` répond `Healthy` ; déploiements GitHub dans l'ordre test, pré-production, production ; les 87 cases cochées sont conservées ; journal identique au précédent.

**Pas encore fait** : essai d'échec volontaire ; reconstruction du site de test ; seconde version pendant une attente d'accord ; contrôle des métriques DORA après resynchronisation.

**Prochaines étapes** : ces essais, puis quota Neon de production et page d'accueil.

### 2026-12-30 02:18 — Nettoyage du dépôt : fichiers gardés sur le PC

**Ce qui a été fait** (branche `docs/clean-steps`) : à la demande de l'utilisateur, les guides PDF, les notes de travail et les règles et le guide de l'assistant local (`.cline`, `.clinerules`, `04-guide-llm-local.md`) sont retirés du dépôt et ignorés par Git. Ils restent sur le PC, et dans l'historique Git.

**Prochaine étape** : fusion de la branche par l'utilisateur.
