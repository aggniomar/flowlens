# FlowLens — Étapes de réalisation (suivi d'avancement)

> **Comment utiliser ce fichier**
> - Chaque tâche terminée est cochée : `- [ ]` devient `- [x]`, avec si possible le lien de la PR à la fin de la ligne.
> - En cas d'interruption, reprendre à la **première case non cochée** de la phase en cours (voir « Où en sommes-nous ? »).
> - **A** = Dev A (backend, données, intégrations). **B** = Dev B (frontend, CI/CD, e-mail, sécurité). **A+B** = ensemble. Répartition indicative **[HYP]**.
> - 🎯 = indispensable pour la démonstration de la séance. ⭐ = objectif bonus (seulement si le MVP est terminé).
> - Références : [`01-cahier-des-charges.md`](01-cahier-des-charges.md) (exigences EF-xx, RG-xx), [`02-projet-detaille.md`](02-projet-detaille.md) (comment faire).

## Où en sommes-nous ?

| Champ | Valeur |
|---|---|
| Phase en cours | Phase 2 — Projets, détection du lien, GitHub et GitLab (2.1 à 2.5 faites ; Phase 1 : répétition de la démo et tag `v0.1.0` restants) |
| Dernière tâche terminée | 2.5 KPI d'activité (`MetricsService`, `/metrics/activity` et `/metrics/timeseries`, tableau de bord Activité), branche `feat/2-5-kpi` |
| Prochaine tâche | Relecture et test manuel de 2.5 par l'utilisateur, puis 2.6 Préparation de la séance 2 |
| Blocages | — |
| Dernière mise à jour | 15/12/2026 |

## Vue d'ensemble

| Phase | Période | Jalon | Avancement |
|---|---|---|---|
| 0. Fondations (dépôt, squelettes, CI, sécurité de base) | 13/12 → 14/12 | — | 90 % |
| 1. Comptes (inscription, e-mail, connexion) | 14/12 → 16/12 | 🎯 Séance 1 — 16/12/2026 | 90 % |
| 2. Projets, détection du lien, GitHub et GitLab, KPI | 16/12 → 19/12 | 🎯 Séance 2 — 19/12/2026 | 70 % |
| 3. DORA, webhooks, Bitbucket, auto-hébergé | 19/12 → 23/12 | — | 0 % |
| 4. DevSecOps, CD, finitions, documentation | 22/12 → 26/12 | 🎯 Séance 3 — 26/12/2026 | 0 % |
| 5. Objectifs bonus | après le 26/12 | — | 0 % |

---

## Phase 0 — Fondations (13/12 → 14/12)

### 0.1 Organisation et dépôt
- [ ] 🎯 A+B — Installer l'assistant IA local (Ollama + Cline) en suivant [`04-guide-llm-local.md`](04-guide-llm-local.md) et tester qu'il répond.
- [ ] 🎯 A+B — Créer le dépôt GitHub `flowlens` (public **[HYP]**, pour CodeQL et SonarQube Cloud gratuits), inviter le coéquipier.
- [x] 🎯 B — Ajouter `README.md`, `.gitignore` (VisualStudio + Node), `LICENSE`, dossier `docs/` avec les documents du projet, et le fichier `.clinerules` fourni à la racine.
- [ ] 🎯 B — Protéger `main` : PR obligatoire, 1 approbation, pas de push forcé (les contrôles obligatoires seront ajoutés au fur et à mesure).
- [x] B — Ajouter `.github/pull_request_template.md` et la convention Conventional Commits dans le README.
- [ ] A+B — Créer un tableau GitHub Projects (optionnel) ou se contenter de ce fichier.
- [ ] 🎯 B — Activer dans *Settings → Code security* : Dependabot alerts, Secret scanning, Push protection.

### 0.2 Backend : squelette .NET
- [x] 🎯 A — Installer .NET SDK 10, PostgreSQL 16, outil `dotnet-ef`. *(PostgreSQL 19 installé ; `dotnet-ef` 10.0.16.)*
- [x] 🎯 A — Créer la solution `backend/FlowLens.sln` avec `FlowLens.Domain`, `FlowLens.Application`, `FlowLens.Infrastructure`, `FlowLens.Api`, `FlowLens.UnitTests`, `FlowLens.IntegrationTests` et leurs références.
- [x] 🎯 A — Configurer `FlowLens.Api` : contrôleurs, OpenAPI + Scalar, Serilog, Problem Details, `/health`, CORS vers `http://localhost:5173`.
- [x] 🎯 A — Ajouter EF Core + Npgsql, `AppDbContext`, première migration vide, connexion via user-secrets. *(Migration `InitialCreate` créée ; chaque développeur renseigne sa chaîne de connexion avec `dotnet user-secrets`.)*
- [x] A — Activer nullable, `TreatWarningsAsErrors`, `.editorconfig`.
- [x] A — Premier test unitaire factice qui passe (xUnit + FluentAssertions).

### 0.3 Frontend : squelette React
- [x] 🎯 B — Créer `frontend/` avec Vite (React + TypeScript), installer Tailwind CSS, shadcn/ui, React Router, TanStack Query, React Hook Form, Zod, Recharts.
- [x] 🎯 B — Mettre en place la mise en page (barre de navigation, zone de contenu) et les routes vides : `/`, `/register`, `/login`, `/check-email`, `/confirm-email`, `/repositories`, `/repositories/:id`.
- [x] B — Configurer ESLint + Prettier, Vitest + Testing Library, un test factice. *(oxlint à la place d'ESLint : typescript-eslint ne prend pas encore en charge TypeScript 7.)*
- [x] B — Client HTTP `api/client.ts` (URL de base depuis `VITE_API_URL`).

### 0.4 CI et sécurité de base
- [x] 🎯 B — Écrire `.github/workflows/ci.yml` (jobs backend et frontend, voir dossier technique §12.3).
- [x] 🎯 B — Écrire `.github/dependabot.yml` (nuget, npm, github-actions, docker ; hebdomadaire). *(docker commenté jusqu'aux Dockerfile de la Phase 4.)*
- [x] 🎯 B — Écrire `.github/workflows/security.yml` avec le job Gitleaks (les autres jobs viennent en Phase 4, mais activer tôt permet de corriger au fil de l'eau).
- [ ] 🎯 B — Ajouter `CI / backend`, `CI / frontend`, `Security / gitleaks` comme contrôles obligatoires sur `main`. *(réglage GitHub à faire à la main : Settings → Rules → Rulesets ; ajouter aussi `CI / commit-messages`.)*
- [ ] A+B — Première PR fusionnée avec pipeline vert. ✅ *Fin de la Phase 0.* *(branche `chore/commit-message-guard` poussée : ouvrir la PR et la fusionner.)*

---

## Phase 1 — Comptes (14/12 → 16/12) — 🎯 Séance 1

### 1.1 Modèle et Identity
- [x] 🎯 A — Entité `User` (hérite de `IdentityUser<Guid>`) avec informations personnelles (prénom, nom, téléphone, poste) et objet valeur `CompanyInfo` (raison sociale, secteur, taille, pays, ville, adresse, site web, identifiant légal) ; `RefreshToken`.
- [x] 🎯 A — Configurer ASP.NET Core Identity (règles de mot de passe EF-02, verrouillage 5 essais / 15 min, `RequireConfirmedEmail`).
- [x] 🎯 A — Migration `InitIdentity` appliquée en local.

### 1.2 E-mail
- [x] 🎯 B — Interface `IEmailSender` + implémentation MailKit, configuration `Smtp__*`.
- [x] 🎯 B — Installer et lancer Mailpit en local.
- [x] 🎯 B — Modèles HTML d'e-mail : confirmation de compte, réinitialisation du mot de passe.

### 1.3 Endpoints d'authentification
- [x] 🎯 A — `POST /auth/register` : validation FluentValidation des deux sections (personnel **et** entreprise obligatoires), création du User, envoi de l'e-mail de confirmation (EF-01 à EF-04).
- [x] 🎯 A — `POST /auth/confirm-email` et `POST /auth/resend-confirmation` (EF-05).
- [x] 🎯 A — `POST /auth/login` : refus si non confirmé (EF-06), JWT 15 min + refresh token en cookie HttpOnly (EF-07).
- [x] 🎯 A — `POST /auth/refresh` (rotation) et `POST /auth/logout` (révocation) (EF-09).
- [x] A — `POST /auth/forgot-password` et `POST /auth/reset-password` (EF-10).
- [x] A — `GET/PUT/DELETE /me` : profil personnel + entreprise, suppression du compte (EF-11, EF-12).
- [x] A — Rate limiting sur `/auth/*`.
- [x] 🎯 A — Tests : inscription OK, e-mail en double, connexion refusée avant confirmation, connexion OK, refresh.

### 1.4 Pages d'authentification
- [x] 🎯 B — Page Inscription : un seul formulaire avec deux sections obligatoires (« Vos informations » et « Votre entreprise »), validation Zod, messages d'erreur.
- [x] 🎯 B — Page « Vérifiez votre boîte mail » avec bouton « Renvoyer le lien ».
- [x] 🎯 B — Page de confirmation (lit `userId` et `token` dans l'URL, appelle l'API, affiche succès ou lien expiré).
- [x] 🎯 B — Page Connexion ; stockage de l'access token en mémoire ; refresh automatique sur 401.
- [x] 🎯 B — Garde de routes `RequireAuth`, bouton Déconnexion.
- [x] B — Pages Mot de passe oublié / Réinitialisation.
- [x] 🎯 B — Page « Mes projets » vide (état « Aucun projet, créez-en un »).
- [x] B — Page Profil (informations personnelles et entreprise modifiables).

### 1.5 Préparation de la séance 1
- [ ] 🎯 A+B — Démonstration répétée : inscription (personnel + entreprise) → e-mail dans Mailpit → confirmation → connexion → page Mes projets.
- [ ] 🎯 A+B — Pipeline CI vert sur `main`, tag `v0.1.0` + release GitHub.
- [ ] A+B — Mettre à jour « Où en sommes-nous ? ». ✅ *Fin de la Phase 1.*

---

## Phase 2 — Projets, détection du lien, GitHub et GitLab (16/12 → 19/12) — 🎯 Séance 2

### 2.1 Projets
- [x] 🎯 A — Entité `Project` (nom, description, état VIDE / EN_ANALYSE / PRÊT / ERREUR / ACCÈS_PERDU), unicité `(user_id, name)` ; migration.
- [x] 🎯 A — Filtre global EF Core « projets de l'utilisateur courant » + 404 sur un projet d'un autre utilisateur (EF-17).
- [x] 🎯 A — `GET/POST /projects`, `GET/PATCH/DELETE /projects/{id}` (EF-13 à EF-16).
- [x] 🎯 B — Page « Mes projets » : cartes (nom, fournisseur, public/privé, état, dernière synchro), état vide, bouton « Nouveau projet ».
- [x] 🎯 B — Assistant « Nouveau projet » étape 1 : nom + description.

### 2.2 Détection du lien
- [x] 🎯 A — `RepositoryLinkDetector` : normalisation (https, `.git`, SSH `git@hôte:chemin`, `/tree/…`, `/-/tree/…`, `/src/…`) et hôtes connus (github.com, gitlab.com, bitbucket.org) (EF-18, EF-19).
- [x] 🎯 A — Test de visibilité sans jeton : public → analyse, sinon → jeton requis (EF-20).
- [x] 🎯 A — Protection SSRF du sondage (HTTPS, refus des IP privées/locales, délai 5 s).
- [x] 🎯 A — Tests unitaires du détecteur : au moins 15 formats de liens différents.
- [x] 🎯 A — `POST /projects/{id}/repository/detect`.
- [x] 🎯 B — Assistant étape 2 : champ « Lien du dépôt », détection en direct (logo du fournisseur, public/privé).
- [x] 🎯 B — Assistant étape 3 (si privé) : champ jeton, guide par fournisseur avec les droits à cocher, choix d'un jeton déjà enregistré.

### 2.3 Jetons et ajout du dépôt
- [x] 🎯 A — Entité `ProviderCredential` (utilisateur + hébergeur, unique) ; `ITokenProtector` (Data Protection, clés persistées).
- [x] 🎯 A — Entités `Repository`, `SyncJob` et tables d'événements (`Commit`, `PullRequest`, `Review`, `PipelineRun`, `Deployment`, `Release`, `Issue`, `Branch`) avec contraintes d'unicité et index ; migration.
- [x] 🎯 A — Interface `IGitProvider` et modèles communs (`RemoteRepository`, `RemoteCommit`, …). *(Les méthodes de collecte et `RemoteCommit`, `RemotePullRequest`… arrivent avec la collecte en 2.4.)*
- [x] 🎯 A — `GitHubProvider` (adresse de base configurable), pagination `Link`, quotas ; jeton technique de la plateforme pour les dépôts publics.
- [x] 🎯 A — `GitLabProvider` (adresse de base configurable), pagination `X-Next-Page`, sous-groupes.
- [x] 🎯 A — `HttpClientFactory` + Polly (3 tentatives, attente exponentielle).
- [x] 🎯 A — `POST /projects/{id}/repository` : vérification avec jeton, enregistrement chiffré, doublon 409, 422 si inaccessible, 202 + jobId (EF-21 à EF-24, EF-27).
- [ ] A — `GET /credentials`, `PUT/DELETE /credentials/{id}` (EF-26) ; `PUT /projects/{id}/repository` (EF-25). *(Fait : `GET /credentials` et `DELETE /credentials/{id}`. Reste : `PUT`.)*
- [ ] B — Page Profil > « Mes jetons d'accès ».

### 2.4 Analyse (synchronisation)
- [x] 🎯 A — Installer Hangfire (stockage PostgreSQL), tableau de bord `/hangfire` en développement uniquement.
- [x] 🎯 A — `SyncOrchestrator` : collecte complète puis incrémentale (curseurs), UPSERT idempotent, états PENDING → RUNNING → SUCCESS/PARTIAL/FAILED, état du projet mis à jour (EF-34, EF-35).
- [x] 🎯 A — Collecte GitHub : commits (avec stats), PR + premier commit, revues, workflow runs, déploiements + statuts, releases, issues, branches.
- [x] 🎯 A — Collecte GitLab : commits (`with_stats`), MR, approbations, pipelines, déploiements, releases, issues, branches.
- [x] 🎯 A — Gestion des quotas (PARTIAL + replanification) et des erreurs (401 → ACCÈS_PERDU, 404 → introuvable) (EF-36).
- [x] 🎯 A — `POST /projects/{id}/sync`, `GET /projects/{id}/sync-jobs`, `GET /sync-jobs/{id}` avec progression par ressource (EF-32).
- [x] 🎯 A — Tests d'intégration des adaptateurs avec WireMock.Net (réponses JSON enregistrées) et test d'idempotence. *(Fait avec notre faux fournisseur `FakeProviderApi` (réponses JSON enregistrées) à la place de WireMock.Net : même principe, sans paquet de plus.)*
- [x] 🎯 B — Écran « Analyse en cours » avec progression (interrogation toutes les 2 s), bouton « Resynchroniser ».
- [x] B — Page du projet : bouton « Supprimer le projet » avec confirmation (dépôt, analyses et données effacés en cascade). *(Ajout demandé pendant le test manuel de 2.4.)*

### 2.5 KPI d'activité (MVP)
- [x] 🎯 A — `MetricsService` : KPI commits (total, par semaine, carte jour × heure, taille, churn).
- [x] 🎯 A — KPI contributeurs (actifs, répartition, équilibre, bus factor, jours actifs).
- [x] 🎯 A — KPI PR/MR (ouvertes, fusionnées, temps de cycle, première revue, revue → fusion, taille, sans revue).
- [x] A — KPI branches, CI (taux de succès, durée médiane), tickets (délai de résolution, bugs), releases.
- [x] 🎯 A — `GET /projects/{id}/metrics/activity` et `/metrics/timeseries` avec filtre `from`/`to` (EF-38, EF-39).
- [x] 🎯 A — Tests unitaires des formules sur un jeu de données de référence.
- [x] 🎯 B — Tableau de bord du projet : en-tête, sélecteur de période (7 j, 30 j, 90 j, tout, personnalisé), onglet Activité avec graphiques Recharts.
  - Fait sur la page du projet : 4 sections de cartes KPI (commits, contributeurs, PR, CI/tickets/releases/branches), commits par semaine, lignes ajoutées/supprimées, carte jour × heure, répartition par contributeur.
- [ ] B — Onglets PR/MR, CI/CD, Tickets, Synchronisations, Paramètres.

### 2.6 Préparation de la séance 2
- [ ] 🎯 A+B — Démonstration : créer un projet avec un lien GitHub public (aucun jeton demandé), puis un projet avec un lien GitLab privé (jeton demandé), analyse, KPI affichés.
- [ ] 🎯 A+B — Créer le projet « FlowLens » avec le lien de notre propre dépôt (auto-mesure).
- [ ] 🎯 A+B — Tag `v0.2.0` + release. Mettre à jour « Où en sommes-nous ? ». ✅ *Fin de la Phase 2.*

---

## Phase 3 — DORA, webhooks, Bitbucket, auto-hébergé (19/12 → 23/12)

### 3.1 Métriques DORA
- [ ] 🎯 A — Sélection de la source de déploiement (Deployments → Releases/Tags → Pipelines « deploy/release » → UNAVAILABLE).
- [ ] 🎯 A — Deployment Frequency, Change Lead Time (DIRECT et PROXY), Change Failure Rate, Failed Deployment Recovery Time, Deployment Rework Rate.
- [ ] 🎯 A — Seuils RG-14 (INSUFFICIENT_DATA), N/A avec motif (RG-15), niveaux Elite/High/Medium/Low configurables.
- [ ] 🎯 A — `GET /projects/{id}/metrics/dora` + cache 5 min invalidé après synchronisation.
- [ ] 🎯 A — Tests unitaires de chaque métrique, y compris les cas limites (dépôt vide, pas de CI, < 3 PR).
- [ ] 🎯 B — 5 cartes DORA sur le tableau de bord : valeur, unité, niveau, badge DIRECT/PROXY/N/A, infobulle de formule (EF-37, EF-40, EF-41).
- [ ] 🎯 B — Fréquence de déploiement et lead time affichés sur les cartes de « Mes projets ».

### 3.2 Webhooks
- [ ] 🎯 A — Installation automatique du webhook si le jeton le permet (secret unique chiffré) ; sinon mode planifié (EF-28).
- [ ] 🎯 A — `POST /webhooks/github/{repoId}` : HMAC SHA-256 en temps constant, déduplication `X-GitHub-Delivery` (EF-29 à EF-31).
- [ ] 🎯 A — `POST /webhooks/gitlab/{repoId}` : `X-Gitlab-Token`, déduplication `X-Gitlab-Event-UUID`.
- [ ] 🎯 A — Mise en file d'une synchronisation incrémentale avec anti-rafale (délai 30 s + verrou par dépôt).
- [ ] 🎯 A — Suppression du webhook chez le fournisseur lors de la suppression du projet ou du changement de lien.
- [ ] 🎯 A — Tâches récurrentes Hangfire : horaire pour les projets sans webhook, nocturne pour tous (EF-33).
- [ ] 🎯 A — Tests : signature valide/invalide, livraison en double.
- [ ] 🎯 A+B — Tester de bout en bout avec ngrok : un push met à jour le tableau de bord sans clic.
- [ ] B — Badge « Temps réel » / « Planifié » sur chaque projet, bouton « Réinstaller le webhook », proposition d'ajouter un jeton pour passer en temps réel (EF-23).

### 3.3 Bitbucket Cloud
- [ ] 🎯 A — `BitbucketProvider` : dépôt, commits (arrêt au dernier sha connu) + diffstat, pull requests + activité, pipelines, déploiements, tags, issues (si activées), branches ; pagination par champ `next`.
- [ ] 🎯 A — Authentification par *Repository Access Token* / *API token* (Bearer) ; pas d'*app password*.
- [ ] 🎯 A — `POST /webhooks/bitbucket/{repoId}` : signature `X-Hub-Signature` (HMAC SHA-256), déduplication `X-Request-UUID` ; création du webhook via `POST /hooks`.
- [ ] 🎯 A — Tests d'intégration WireMock avec des réponses Bitbucket enregistrées.
- [ ] 🎯 B — Guide de création de jeton Bitbucket dans l'assistant.

### 3.4 Instances auto-hébergées
- [ ] 🎯 A — Sondage des hôtes inconnus dans le détecteur : GitLab (`/api/v4/version` ou `/api/v4/projects/…`), GitHub Enterprise Server (`/api/v3/meta`) ; cache 24 h par hôte.
- [ ] 🎯 A — Brancher les adaptateurs GitLab et GitHub sur l'adresse détectée ; message « Instance injoignable » en cas de délai/DNS/certificat.
- [ ] A — Reconnaissance (sans prise en charge) de Gitea, Bitbucket Data Center et Azure DevOps : message « Fournisseur reconnu, pas encore pris en charge ».
- [ ] 🎯 A+B — Tester avec une instance GitLab auto-hébergée réelle (instance publique d'une organisation, ou GitLab CE sur une VM) **[HYP]**.
- [ ] A+B — Mettre à jour « Où en sommes-nous ? ». ✅ *Fin de la Phase 3.*

---

## Phase 4 — DevSecOps, CD, finitions (22/12 → 26/12) — 🎯 Séance 3

### 4.1 DevSecOps (obligatoire pour le 26/12)
- [ ] 🎯 B — Vérifier que Dependabot ouvre bien des PR et que les alertes sont actives ; traiter les alertes critiques.
- [ ] 🎯 B — Vérifier Secret scanning + Push protection (test : tenter de pousser un faux jeton sur une branche jetable).
- [ ] 🎯 B — Ajouter le job CodeQL (`csharp`, `javascript-typescript`) dans `security.yml` ; corriger les alertes élevées.
- [ ] 🎯 B — Créer le projet sur SonarQube Cloud, ajouter le secret `SONAR_TOKEN`, `sonar-project.properties`, jobs Sonar backend (avec couverture) et frontend ; quality gate au vert.
- [ ] 🎯 B — Écrire les `Dockerfile` backend (multi-étapes, image `aspnet` non-root) et frontend (build Node → Nginx non-root).
- [ ] 🎯 B — Scan Trivy des images (CRITICAL/HIGH bloquants) dans `cd.yml`.
- [ ] 🎯 B — Ajouter `Security / codeql`, `SonarCloud` aux contrôles obligatoires de `main`.
- [ ] B — Section « Sécurité » dans le README (outils, comment lire les résultats).
- [ ] ⭐ B — OWASP ZAP baseline après déploiement staging, SBOM CycloneDX, signature Cosign.

### 4.2 Livraison continue
- [ ] 🎯 B — Écrire `cd.yml` : build images → Trivy → push GHCR (sur `main` et tags `v*`).
- [ ] 🎯 B — Écrire `deploy/deploy.sh` (sans Docker Compose) et `deploy/nginx-site.conf`.
- [ ] 🎯 B — Tester `deploy.sh` sur une VM locale (ou WSL) en attendant les serveurs.
- [ ] B — Créer les environnements GitHub `staging` et `production` (approbation manuelle sur production), secrets SSH.
- [ ] B — Dès réception des serveurs : installer Docker, Nginx, certbot, PostgreSQL ; activer les jobs de déploiement.

### 4.3 Qualité et finitions
- [ ] 🎯 A — Couverture du moteur de métriques ≥ 80 %.
- [ ] 🎯 A+B — Gestion des erreurs côté UI (toasts, états vides, chargement), messages en français.
- [ ] 🎯 A+B — Revue de sécurité rapide : en-têtes HTTP (CSP, HSTS), CORS, aucun secret dans le dépôt, jetons jamais renvoyés.
- [ ] A — Nettoyage automatique des comptes non confirmés après 7 jours (RG-05).
- [ ] B — Responsive mobile de base.

### 4.4 Documentation et soutenance
- [ ] 🎯 A+B — README : présentation, captures d'écran, installation locale, variables d'environnement.
- [ ] 🎯 A+B — Mettre à jour `docs/` (cahier des charges, dossier technique) avec ce qui a réellement été fait.
- [ ] 🎯 A+B — Préparer le scénario de démonstration (section 21 du cahier des charges) : un lien GitHub, un GitLab privé, un Bitbucket, un GitLab auto-hébergé.
- [ ] 🎯 A+B — Répétition complète : parcours utilisateur, pipeline CI/CD, onglet Security, SonarQube Cloud.
- [ ] 🎯 A+B — Tag `v1.0.0` + release. ✅ *Fin du MVP.*

---

## Phase 5 — Objectifs bonus (après le 26/12, par ordre de valeur)

- [ ] ⭐ Plusieurs dépôts dans un même projet, métriques agrégées (F21).
- [ ] ⭐ OAuth GitHub / GitLab / Bitbucket (remplace la saisie du jeton) (F22).
- [ ] ⭐ Azure DevOps, Bitbucket Data Center, Gitea / Forgejo (F23).
- [ ] ⭐ KPI avancés : langages, hotspots, propriété du code, workflows instables (F24).
- [ ] ⭐ Comparaison de plusieurs projets sur une même période (F25).
- [ ] ⭐ Export PDF / CSV d'un tableau de bord (F26).
- [ ] ⭐ Notifications e-mail : échec de synchronisation, dégradation d'une métrique (F27).
- [ ] ⭐ Authentification à deux facteurs (F28).
- [ ] ⭐ Mode sombre, interface FR/EN (F29).
- [ ] ⭐ Tests bout en bout Playwright dans la CI.
- [ ] ⭐ Observabilité : OpenTelemetry + Grafana.

---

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
| 13/12/2026 | Assistant IA local : Ollama + `qwen3-coder:30b` dans VS Code via Cline, règles dans `.clinerules`. |
| 13/12/2026 | Frontend : React 19 + TypeScript 7 + Vite 8 (versions actuelles du modèle Vite) ; linter oxlint au lieu d'ESLint (typescript-eslint incompatible avec TS 7) ; FluentAssertions 7.x (licence Apache 2.0, la v8 est sous licence commerciale). |
| 13/12/2026 | Modèles Ollama stockés sur `D:\ollama\models` (variable `OLLAMA_MODELS`) ; variante `qwen3-coder-32k` (contexte 32K) créée, testée : 33 %/67 % CPU/GPU. |
| 13/12/2026 | MVP : GitHub, GitLab, Bitbucket Cloud, GitLab auto-hébergé, GitHub Enterprise Server. Bonus : Azure DevOps, Bitbucket Data Center, Gitea. |
