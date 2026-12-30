# FlowLens — Étapes de réalisation

> Ce que nous avons construit, étape par étape, dans l'ordre de réalisation.
> - Ce fichier ne contient que du travail **terminé**. Pour ajouter une étape : l'écrire quand elle commence, la cocher quand elle est vérifiée.
> - **A** = Dev A (backend, données, intégrations). **B** = Dev B (frontend, CI/CD, e-mail, sécurité). **A+B** = ensemble.
> - Références : [`01-cahier-des-charges.md`](01-cahier-des-charges.md) (exigences EF-xx, RG-xx), [`02-projet-detaille.md`](02-projet-detaille.md) (comment c'est fait).
> - Dates, décisions et comptes rendus : [`13-journal.md`](13-journal.md).

## Vue d'ensemble

| Phase | Résultat |
|---|---|
| 0. Fondations | Dépôt, squelettes backend et frontend, CI, sécurité de base |
| 1. Comptes | Inscription, e-mail de confirmation, connexion, profil |
| 2. Projets et analyse | Lien détecté, collecte GitHub et GitLab, indicateurs d'activité |
| 3. Mise en ligne | Indicateurs corrigés, image unique, site sur Azure |
| 4. Métriques DORA | Les 5 métriques, avec leur niveau et leur fiabilité |
| 5. Terraform et trois environnements | Test, pré-production et production, avec accord avant la production |

---

## Phase 0 — Fondations

### 0.0 Assistant IA local
- [x] A+B — Installer l'assistant IA local (Ollama + Cline) en suivant [`04-guide-llm-local.md`](04-guide-llm-local.md) et tester qu'il répond.
  - Ollama + `qwen3-coder:30b` dans VS Code via Cline, règles du projet dans `.clinerules`.
  - Modèles Ollama stockés sur `D:\ollama\models` (variable `OLLAMA_MODELS`) ; variante `qwen3-coder-32k` (contexte 32K) créée et testée : 33 %/67 % CPU/GPU.

### 0.1 Organisation et dépôt
- [x] A+B — Créer le dépôt GitHub public `flowlens`.
- [x] B — Ajouter `README.md`, `.gitignore` (VisualStudio + Node), `LICENSE`, dossier `docs/` avec les documents du projet, et le fichier `.clinerules` fourni à la racine.
- [x] B — Protéger `main` : PR obligatoire, pas de push forcé. *(Aucune approbation exigée par la règle GitHub.)*
- [x] B — Ajouter `.github/pull_request_template.md` et la convention Conventional Commits dans le README.

### 0.2 Backend : squelette .NET
- [x] A — Installer .NET SDK 10, PostgreSQL 16, outil `dotnet-ef`. *(PostgreSQL 19 installé ; `dotnet-ef` 10.0.16.)*
- [x] A — Créer la solution `backend/FlowLens.sln` avec `FlowLens.Domain`, `FlowLens.Application`, `FlowLens.Infrastructure`, `FlowLens.Api`, `FlowLens.UnitTests`, `FlowLens.IntegrationTests` et leurs références.
- [x] A — Configurer `FlowLens.Api` : contrôleurs, OpenAPI + Scalar, Serilog, Problem Details, `/health`, CORS vers `http://localhost:5173`.
- [x] A — Ajouter EF Core + Npgsql, `AppDbContext`, première migration vide, connexion via user-secrets. *(Migration `InitialCreate` créée ; chaque développeur renseigne sa chaîne de connexion avec `dotnet user-secrets`.)*
- [x] A — Activer nullable, `TreatWarningsAsErrors`, `.editorconfig`.
- [x] A — Premier test unitaire factice qui passe (xUnit + FluentAssertions).

### 0.3 Frontend : squelette React
- [x] B — Créer `frontend/` avec Vite (React + TypeScript), installer Tailwind CSS, shadcn/ui, React Router, TanStack Query, React Hook Form, Zod, Recharts.
- [x] B — Mettre en place la mise en page (barre de navigation, zone de contenu) et les routes vides : `/`, `/register`, `/login`, `/check-email`, `/confirm-email`, `/repositories`, `/repositories/:id`.
- [x] B — Configurer ESLint + Prettier, Vitest + Testing Library, un test factice. *(oxlint à la place d'ESLint : typescript-eslint ne prend pas encore en charge TypeScript 7.)*
- [x] B — Client HTTP `api/client.ts` (URL de base depuis `VITE_API_URL`).

### 0.4 CI et sécurité de base
- [x] B — Écrire `.github/workflows/ci.yml` (jobs backend et frontend, voir dossier technique §12.3).
- [x] B — Écrire `.github/dependabot.yml` (nuget, npm, github-actions, docker ; hebdomadaire).
- [x] B — Écrire `.github/workflows/security.yml` avec le job Gitleaks.
- [x] B — Ajouter `backend`, `frontend`, `gitleaks` et `commit-messages` comme contrôles obligatoires sur `main`.
- [x] A+B — Première PR fusionnée avec pipeline vert.

---

## Phase 1 — Comptes

### 1.1 Modèle et Identity
- [x] A — Entité `User` (hérite de `IdentityUser<Guid>`) avec informations personnelles (prénom, nom, téléphone, poste) et objet valeur `CompanyInfo` (raison sociale, secteur, taille, pays, ville, adresse, site web, identifiant légal) ; `RefreshToken`.
- [x] A — Configurer ASP.NET Core Identity (règles de mot de passe EF-02, verrouillage 5 essais / 15 min, `RequireConfirmedEmail`).
- [x] A — Migration `InitIdentity` appliquée en local.

### 1.2 E-mail
- [x] B — Interface `IEmailSender` + implémentation MailKit, configuration `Smtp__*`.
- [x] B — Installer et lancer Mailpit en local.
- [x] B — Modèles HTML d'e-mail : confirmation de compte, réinitialisation du mot de passe.

### 1.3 Endpoints d'authentification
- [x] A — `POST /auth/register` : validation FluentValidation des deux sections (personnel **et** entreprise obligatoires), création du User, envoi de l'e-mail de confirmation (EF-01 à EF-04).
- [x] A — `POST /auth/confirm-email` et `POST /auth/resend-confirmation` (EF-05).
- [x] A — `POST /auth/login` : refus si non confirmé (EF-06), JWT 15 min + refresh token en cookie HttpOnly (EF-07).
- [x] A — `POST /auth/refresh` (rotation) et `POST /auth/logout` (révocation) (EF-09).
- [x] A — `POST /auth/forgot-password` et `POST /auth/reset-password` (EF-10).
- [x] A — `GET/PUT/DELETE /me` : profil personnel + entreprise, suppression du compte (EF-11, EF-12).
- [x] A — Rate limiting sur `/auth/*`.
- [x] A — Tests : inscription OK, e-mail en double, connexion refusée avant confirmation, connexion OK, refresh.

### 1.4 Pages d'authentification
- [x] B — Page Inscription : un seul formulaire avec deux sections obligatoires (« Vos informations » et « Votre entreprise »), validation Zod, messages d'erreur.
- [x] B — Page « Vérifiez votre boîte mail » avec bouton « Renvoyer le lien ».
- [x] B — Page de confirmation (lit `userId` et `token` dans l'URL, appelle l'API, affiche succès ou lien expiré).
- [x] B — Page Connexion ; stockage de l'access token en mémoire ; refresh automatique sur 401.
- [x] B — Garde de routes `RequireAuth`, bouton Déconnexion.
- [x] B — Pages Mot de passe oublié / Réinitialisation.
- [x] B — Page « Mes projets » vide (état « Aucun projet, créez-en un »).
- [x] B — Page Profil (informations personnelles et entreprise modifiables).

---

## Phase 2 — Projets et analyse

### 2.1 Projets
- [x] A — Entité `Project` (nom, description, état VIDE / EN_ANALYSE / PRÊT / ERREUR / ACCÈS_PERDU), unicité `(user_id, name)` ; migration.
- [x] A — Filtre global EF Core « projets de l'utilisateur courant » + 404 sur un projet d'un autre utilisateur (EF-17).
- [x] A — `GET/POST /projects`, `GET/PATCH/DELETE /projects/{id}` (EF-13 à EF-16).
- [x] B — Page « Mes projets » : cartes (nom, fournisseur, public/privé, état, dernière synchro), état vide, bouton « Nouveau projet ».
- [x] B — Assistant « Nouveau projet » étape 1 : nom + description.

### 2.2 Détection du lien
- [x] A — `RepositoryLinkDetector` : normalisation (https, `.git`, SSH `git@hôte:chemin`, `/tree/…`, `/-/tree/…`, `/src/…`) et hôtes connus (github.com, gitlab.com, bitbucket.org) (EF-18, EF-19).
- [x] A — Test de visibilité sans jeton : public → analyse, sinon → jeton requis (EF-20).
- [x] A — Protection SSRF du sondage (HTTPS, refus des IP privées/locales, délai 5 s).
- [x] A — Tests unitaires du détecteur : au moins 15 formats de liens différents.
- [x] A — `POST /projects/{id}/repository/detect`.
- [x] B — Assistant étape 2 : champ « Lien du dépôt », détection en direct (logo du fournisseur, public/privé).
- [x] B — Assistant étape 3 (si privé) : champ jeton, guide par fournisseur avec les droits à cocher, choix d'un jeton déjà enregistré.

### 2.3 Jetons et ajout du dépôt
- [x] A — Entité `ProviderCredential` (utilisateur + hébergeur, unique) ; `ITokenProtector` (Data Protection, clés persistées).
- [x] A — Entités `Repository`, `SyncJob` et tables d'événements (`Commit`, `PullRequest`, `Review`, `PipelineRun`, `Deployment`, `Release`, `Issue`, `Branch`) avec contraintes d'unicité et index ; migration.
- [x] A — Interface `IGitProvider` et modèles communs (`RemoteRepository`, `RemoteCommit`, …). *(Les méthodes de collecte et `RemoteCommit`, `RemotePullRequest`… arrivent avec la collecte en 2.4.)*
- [x] A — `GitHubProvider` (adresse de base configurable), pagination `Link`, quotas ; jeton technique de la plateforme pour les dépôts publics.
- [x] A — `GitLabProvider` (adresse de base configurable), pagination `X-Next-Page`, sous-groupes.
- [x] A — `HttpClientFactory` + Polly (3 tentatives, attente exponentielle).
- [x] A — `POST /projects/{id}/repository` : vérification avec jeton, enregistrement chiffré, doublon 409, 422 si inaccessible, 202 + jobId (EF-21 à EF-24, EF-27).
- [x] A — `GET /credentials` et `DELETE /credentials/{id}` : voir et supprimer ses jetons (EF-26).

### 2.4 Analyse (synchronisation)
- [x] A — Installer Hangfire (stockage PostgreSQL), tableau de bord `/hangfire` en développement uniquement.
- [x] A — `SyncOrchestrator` : collecte complète puis incrémentale (curseurs), UPSERT idempotent, états PENDING → RUNNING → SUCCESS/PARTIAL/FAILED, état du projet mis à jour (EF-34, EF-35).
- [x] A — Collecte GitHub : commits (avec stats), PR + premier commit, revues, workflow runs, déploiements + statuts, releases, issues, branches.
- [x] A — Collecte GitLab : commits (`with_stats`), MR, approbations, pipelines, déploiements, releases, issues, branches.
- [x] A — Gestion des quotas (PARTIAL + replanification) et des erreurs (401 → ACCÈS_PERDU, 404 → introuvable) (EF-36).
- [x] A — `POST /projects/{id}/sync`, `GET /projects/{id}/sync-jobs`, `GET /sync-jobs/{id}` avec progression par ressource (EF-32).
- [x] A — Tests d'intégration des adaptateurs avec WireMock.Net (réponses JSON enregistrées) et test d'idempotence. *(Fait avec notre faux fournisseur `FakeProviderApi` (réponses JSON enregistrées) à la place de WireMock.Net : même principe, sans paquet de plus.)*
- [x] B — Écran « Analyse en cours » avec progression (interrogation toutes les 2 s), bouton « Resynchroniser ».
- [x] B — Page du projet : bouton « Supprimer le projet » avec confirmation (dépôt, analyses et données effacés en cascade). *(Ajout demandé pendant le test manuel de 2.4.)*

### 2.5 Indicateurs d'activité
- [x] A — `MetricsService` : KPI commits (total, par semaine, carte jour × heure, taille, churn).
- [x] A — KPI contributeurs (actifs, répartition, équilibre, bus factor, jours actifs).
- [x] A — KPI PR/MR (ouvertes, fusionnées, temps de cycle, première revue, revue → fusion, taille, sans revue).
- [x] A — KPI branches, CI (taux de succès, durée médiane), tickets (délai de résolution, bugs), releases.
- [x] A — `GET /projects/{id}/metrics/activity` et `/metrics/timeseries` avec filtre `from`/`to` (EF-38, EF-39).
- [x] A — Tests unitaires des formules sur un jeu de données de référence.
- [x] B — Tableau de bord du projet : en-tête, sélecteur de période (7 j, 30 j, 90 j, tout, personnalisé), onglet Activité avec graphiques Recharts.
  - Fait sur la page du projet : 4 sections de cartes KPI (commits, contributeurs, PR, CI/tickets/releases/branches), commits par semaine, lignes ajoutées/supprimées, carte jour × heure, répartition par contributeur.

---

## Phase 3 — Mise en ligne

### 3.1 Corrections des indicateurs
- [x] Commits manquants : la liste complète est relue à chaque synchronisation.
- [x] Lignes comptées deux fois : les commits de fusion comptent comme commits, avec 0 ligne.
- [x] Carte « Pull requests », branches inactives et fuseau de la carte jour × heure corrigés.
- [x] Inscriptions simultanées avec le même e-mail : réponse neutre au lieu d'une erreur 500.
- [x] Guide des indicateurs : [`05-indicateurs.md`](05-indicateurs.md).

### 3.2 Image et livraison continue
- [x] B — Écrire les `Dockerfile` backend (multi-étapes, image `aspnet` non-root) et frontend (build Node → Nginx non-root). *(Une seule image : l'API `aspnet` non-root sert aussi le site, sans Nginx.)*
- [x] Clés Data Protection gardées en base, chiffrées avec un secret extérieur ; migrations appliquées au démarrage.
- [x] E-mails par l'API Brevo en ligne, Mailpit en local.
- [x] B — Écrire `cd.yml` : image → essai → GHCR → Azure App Service → vérification de la version en ligne.
- [x] B — Environnement GitHub `production`.

### 3.3 Site en ligne
- [x] Base PostgreSQL chez Neon, site sur Azure App Service (B1), alerte de budget.
- [x] Version en ligne visible dans `/version.txt`, état du site dans `/health`.
- [x] A+B — Créer le projet « FlowLens » avec le lien de notre propre dépôt (auto-mesure).
- [x] Guide de mise en ligne : [`06-deploiement.md`](06-deploiement.md).

---

## Phase 4 — Métriques DORA

### 4.1 Calcul et affichage
- [x] Conception et plan : [`07-conception-dora.md`](07-conception-dora.md), [`08-plan-dora.md`](08-plan-dora.md).
- [x] Commits reliés aux déploiements par l'historique Git (parents des commits), pas par les dates.
- [x] A — Sélection de la source de déploiement (Deployments → Releases/Tags → Pipelines « deploy/release » → UNAVAILABLE).
- [x] A — Deployment Frequency, Change Lead Time (DIRECT et PROXY), Change Failure Rate, Failed Deployment Recovery Time, Deployment Rework Rate.
- [x] A — Seuils RG-14 (INSUFFICIENT_DATA), N/A avec motif (RG-15), niveaux Elite/High/Medium/Low configurables.
- [x] A — `GET /projects/{id}/metrics/dora` + cache 5 min invalidé après synchronisation.
- [x] A — Tests unitaires de chaque métrique, y compris les cas limites (dépôt vide, pas de CI, < 3 PR).
- [x] B — 5 cartes DORA sur le tableau de bord : valeur, unité, niveau, badge DIRECT/PROXY/N/A, infobulle de formule (EF-37, EF-40, EF-41).
- [x] B — Fréquence de déploiement et lead time affichés sur les cartes de « Mes projets ».

### 4.2 Messages du site
- [x] Rappel de regarder dans les courriers indésirables (inscription, mot de passe oublié).
- [x] Bitbucket affiché « Bientôt disponible », sans demander de jeton.

---

## Phase 5 — Terraform et trois environnements

Plan détaillé : [`10-plan-terraform.md`](10-plan-terraform.md).

### 5.1 Préparation
- [x] Terraform et Azure CLI installés, connexion à Azure.
- [x] Mémoire de Terraform (*state*) dans un stockage Azure privé, avec versions conservées ; secrets ignorés par Git.

### 5.2 Site existant décrit en code
- [x] Module `site` : un moule commun aux trois sites.
- [x] Groupe, plan B1 et site de production importés sans être recréés ; verrous contre la suppression.

### 5.3 Test et pré-production
- [x] Deux sites créés par Terraform sur le même plan B1, chacun avec sa base et ses secrets.

### 5.4 Une version, trois sites
- [x] `deploy.yml` : dépose une image sur un site et vérifie que cette version répond.
- [x] `cd.yml` : une seule image, puis test, pré-production et production.
- [x] Accord humain obligatoire avant la production, déploiement limité à `main`.
- [x] `ci.yml` : contrôle des fichiers Terraform.
- [x] Première version passée par les trois sites ([PR 38](https://github.com/aggniomar/flowlens/pull/38)).
