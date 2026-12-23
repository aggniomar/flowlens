# FlowLens — Dossier technique détaillé

> Document de référence pour l'équipe (AGGNI Omar, EZZAARI Yassir). Il décrit **comment** le système est construit. Le **quoi** (exigences, règles, périmètre) est dans [`01-cahier-des-charges.md`](01-cahier-des-charges.md). L'avancement se suit dans [`03-etapes-de-realisation.md`](03-etapes-de-realisation.md).
>
> Les diagrammes sont écrits en Mermaid : ils s'affichent directement sur GitHub, GitLab, VS Code (extension *Markdown Preview Mermaid Support*) et Obsidian.
>
> **[HYP]** = hypothèse de l'équipe, à confirmer.

## Sommaire

1. [Vue d'ensemble en une page](#1-vue-densemble-en-une-page)
2. [Carte du système (contexte)](#2-carte-du-système-contexte)
3. [Architecture logicielle](#3-architecture-logicielle)
4. [Arborescence du dépôt](#4-arborescence-du-dépôt)
5. [Modèle de données](#5-modèle-de-données)
6. [Parcours et flux (diagrammes de séquence)](#6-parcours-et-flux)
7. [Synchronisation et webhooks](#7-synchronisation-et-webhooks)
8. [Moteur de métriques](#8-moteur-de-métriques)
9. [API REST](#9-api-rest)
10. [Frontend](#10-frontend)
11. [Sécurité](#11-sécurité)
12. [CI/CD avec GitHub Actions](#12-cicd-avec-github-actions)
13. [DevSecOps](#13-devsecops)
14. [Déploiement](#14-déploiement)
15. [Configuration et variables d'environnement](#15-configuration-et-variables-denvironnement)
16. [Mise en route locale](#16-mise-en-route-locale)
17. [Conventions de travail](#17-conventions-de-travail)
18. [Planning](#18-planning)

---

## 1. Vue d'ensemble en une page

| Sujet | Décision |
|---|---|
| Produit | Application web où l'utilisateur crée des projets, colle le lien du dépôt de chacun, et obtient un tableau de bord avec les métriques DORA et les KPI d'activité. |
| Comptes | Un seul type de compte. L'inscription demande **à la fois** les informations personnelles et celles de l'entreprise (stockées dans le profil). Pas d'invitations ni de partage. |
| Fournisseurs MVP | GitHub, GitLab, Bitbucket Cloud, GitLab auto-hébergé, GitHub Enterprise Server. Bonus : Azure DevOps, Bitbucket Data Center, Gitea/Forgejo. |
| Détection | Le fournisseur et la visibilité (public/privé) sont déduits du lien ; un jeton n'est demandé que pour un dépôt privé. |
| Backend | .NET 10 LTS, ASP.NET Core Web API, C#, EF Core 10, ASP.NET Core Identity, Hangfire. |
| Frontend | React 18 + TypeScript + Vite, TanStack Query, React Router, Tailwind + shadcn/ui, Recharts. |
| Base de données | PostgreSQL 16. |
| Collecte | `RepositoryLinkDetector` + adaptateurs `IGitProvider` (GitHub/GHES, GitLab cloud/auto-hébergé, Bitbucket). Webhooks = déclencheurs ; resynchronisation horaire sans webhook, nocturne pour tous, et manuelle. |
| Accès aux dépôts privés | Jeton collé par l'utilisateur, chiffré, réutilisé pour le même hébergeur ; OAuth en bonus. |
| CI/CD | GitHub Actions : `ci.yml`, `security.yml`, `cd.yml`. Images dans GHCR. Déploiement SSH sans Docker Compose. |
| DevSecOps (MVP, 26/12) | Dependabot, Gitleaks, CodeQL, SonarQube Cloud, Trivy. |
| Échéances | 16/12 (comptes + CI), 19/12 (projets, détection du lien, GitHub + GitLab, KPI), 26/12 (DORA, webhooks, Bitbucket, auto-hébergé, DevSecOps, CD). |

## 2. Carte du système (contexte)

```mermaid
flowchart TB
    U([Utilisateur])
    V([Visiteur])
    subgraph DMH[FlowLens]
        WEB[Application web React]
        API[API ASP.NET Core]
        JOBS[Workers Hangfire]
        DB[(PostgreSQL)]
    end
    GH[(GitHub / GHES)]
    GL[(GitLab cloud / auto-hébergé)]
    BB[(Bitbucket Cloud)]
    SMTP[(Serveur e-mail)]
    V -->|s'inscrit : infos personnelles + entreprise| WEB
    U -->|crée ses projets, colle les liens, consulte les tableaux de bord| WEB
    WEB -->|JSON / HTTPS| API
    API --> DB
    JOBS --> DB
    API -->|enfile| JOBS
    JOBS -->|lit les données| GH
    JOBS -->|lit les données| GL
    JOBS -->|lit les données| BB
    API -->|détecte, crée les webhooks| GH
    API -->|détecte, crée les webhooks| GL
    API -->|détecte, crée les webhooks| BB
    GH -->|webhooks| API
    GL -->|webhooks| API
    BB -->|webhooks| API
    API -->|confirmation, réinitialisation| SMTP
```

## 3. Architecture logicielle

### 3.1 Vue déploiement

```mermaid
flowchart LR
    subgraph Client
        B[Navigateur]
    end
    subgraph Serveur
        N[Nginx<br/>HTTPS, fichiers React]
        API[API ASP.NET Core<br/>REST + Webhooks]
        W[Workers Hangfire<br/>synchronisation]
        DB[(PostgreSQL)]
    end
    subgraph Externes
        GH[API GitHub / GHES]
        GL[API GitLab cloud ou auto-hébergé]
        BB[API Bitbucket Cloud]
        SMTP[Serveur SMTP]
    end
    B -->|HTTPS| N
    N -->|/api| API
    API --> DB
    W --> DB
    API -->|file de travaux| W
    W --> GH
    W --> GL
    W --> BB
    API --> GH
    API --> GL
    API --> BB
    GH -->|webhooks| N
    GL -->|webhooks| N
    BB -->|webhooks| N
    API --> SMTP
```

### 3.2 Clean Architecture (couches du backend)

```mermaid
flowchart TB
    subgraph Api[FlowLens.Api]
        C[Contrôleurs REST]
        WH[Contrôleur Webhooks]
        MW[Middlewares : erreurs, corrélation, rate limiting]
    end
    subgraph App[FlowLens.Application]
        UC[Cas d'utilisation / services]
        ME[Moteur de métriques]
        INT[Interfaces : IGitProvider, IRepositoryLinkDetector, IEmailSender, ITokenProtector, IAppDbContext]
        DTO[DTO + validateurs FluentValidation]
    end
    subgraph Dom[FlowLens.Domain]
        ENT[Entités + énumérations + règles]
    end
    subgraph Infra[FlowLens.Infrastructure]
        EF[EF Core + migrations]
        DET[RepositoryLinkDetector]
        GHA[GitHubProvider]
        GLA[GitLabProvider]
        BBA[BitbucketProvider]
        MAIL[MailKitEmailSender]
        DP[DataProtection TokenProtector]
        HF[Jobs Hangfire]
    end
    Api --> App
    App --> Dom
    Infra --> App
    Infra --> Dom
    Api -.injection de dépendances.-> Infra
```

Règle : les dépendances pointent vers l'intérieur. `Domain` ne dépend de rien ; `Application` ne connaît que des interfaces ; `Infrastructure` les implémente ; `Api` assemble le tout.

### 3.3 Composants clés

| Composant | Responsabilité |
|---|---|
| `AuthController` / `AuthService` | Inscription (personnel + entreprise), confirmation, connexion, rafraîchissement, mot de passe oublié. |
| `MeController` | Profil personnel et informations de l'entreprise, suppression du compte. |
| `ProjectsController` / `ProjectService` | Création, liste, renommage, suppression des projets. |
| `RepositoryLinkDetector` | Normalise le lien, identifie le fournisseur (hôtes connus + sondage des instances auto-hébergées), teste la visibilité. Protégé contre le SSRF. |
| `ProjectRepositoryService` | Ajout / remplacement du lien, vérification avec le jeton, installation du webhook, lancement de l'analyse. |
| `CredentialsController` / `CredentialService` | Jetons par hébergeur : validation, chiffrement, réutilisation, remplacement. |
| `WebhooksController` | Vérification de signature, déduplication, mise en file. |
| `SyncOrchestrator` (job Hangfire) | Collecte incrémentale ressource par ressource, gestion des quotas et des états. |
| `GitHubProvider`, `GitLabProvider`, `BitbucketProvider` | Appels HTTP (adresse de base configurable pour l'auto-hébergé), pagination, conversion vers le modèle commun. |
| `MetricsService` | Calcul des KPI d'activité par projet. |
| `DoraMetricsService` | Choix de la source de déploiement et calcul des métriques DORA, cache 5 minutes. |
| `ProjectOwnerFilter` | Garantit que chaque requête ne touche que les projets de l'utilisateur connecté. |

### 3.4 Interface fournisseur

```csharp
public interface IRepositoryLinkDetector
{
    // Ex. "git@gitlab.entreprise.ma:equipe/backend.git" -> GitLab, auto-hébergé, "equipe/backend"
    Task<DetectionResult> DetectAsync(string rawUrl, CancellationToken ct);
}

public interface IGitProvider
{
    ProviderType Type { get; }                       // GitHub, GitLab, Bitbucket
    Task<bool> ProbeAsync(Uri host, CancellationToken ct);   // reconnaît une instance auto-hébergée
    Task<RemoteRepository?> TryGetPublicRepositoryAsync(RepoLocator repo, CancellationToken ct);
    Task<ProviderIdentity> ValidateTokenAsync(Uri host, string token, CancellationToken ct);
    Task<RemoteRepository> GetRepositoryAsync(RepoLocator repo, string? token, CancellationToken ct);

    IAsyncEnumerable<RemoteCommit>      GetCommitsAsync(SyncContext ctx, DateTimeOffset? since, CancellationToken ct);
    IAsyncEnumerable<RemotePullRequest> GetPullRequestsAsync(SyncContext ctx, DateTimeOffset? updatedSince, CancellationToken ct);
    IAsyncEnumerable<RemoteReview>      GetReviewsAsync(SyncContext ctx, int prNumber, CancellationToken ct);
    IAsyncEnumerable<RemotePipelineRun> GetPipelineRunsAsync(SyncContext ctx, DateTimeOffset? updatedSince, CancellationToken ct);
    IAsyncEnumerable<RemoteDeployment>  GetDeploymentsAsync(SyncContext ctx, CancellationToken ct);
    IAsyncEnumerable<RemoteRelease>     GetReleasesAsync(SyncContext ctx, CancellationToken ct);
    IAsyncEnumerable<RemoteIssue>       GetIssuesAsync(SyncContext ctx, DateTimeOffset? updatedSince, CancellationToken ct);
    IAsyncEnumerable<RemoteBranch>      GetBranchesAsync(SyncContext ctx, CancellationToken ct);

    Task<WebhookRegistration> CreateWebhookAsync(SyncContext ctx, Uri callback, string secret, CancellationToken ct);
    Task DeleteWebhookAsync(SyncContext ctx, string webhookId, CancellationToken ct);
    WebhookVerification VerifyWebhook(HttpRequest request, string body, string secret);
}
```

`IAsyncEnumerable` permet de traiter page par page sans tout charger en mémoire. Ajouter Azure DevOps ou Gitea = écrire une nouvelle classe, l'enregistrer dans l'injection de dépendances et ajouter sa sonde au détecteur.

## 4. Arborescence du dépôt

```text
flowlens/
├── .github/
│   ├── workflows/
│   │   ├── ci.yml              # build + tests backend et frontend
│   │   ├── security.yml        # Gitleaks, CodeQL, SonarQube Cloud
│   │   └── cd.yml              # images Docker, Trivy, GHCR, déploiement SSH
│   ├── dependabot.yml
│   └── pull_request_template.md
├── backend/
│   ├── FlowLens.sln
│   ├── src/
│   │   ├── FlowLens.Domain/
│   │   ├── FlowLens.Application/
│   │   ├── FlowLens.Infrastructure/
│   │   └── FlowLens.Api/
│   ├── tests/
│   │   ├── FlowLens.UnitTests/
│   │   └── FlowLens.IntegrationTests/
│   └── Dockerfile
├── frontend/
│   ├── src/
│   │   ├── api/                # client HTTP + hooks TanStack Query
│   │   ├── components/         # composants UI (shadcn) + graphiques
│   │   ├── features/           # auth, repositories, metrics, company
│   │   ├── pages/
│   │   └── routes.tsx
│   ├── Dockerfile
│   └── nginx.conf
├── deploy/
│   ├── deploy.sh               # remplace docker compose : pull + run des conteneurs
│   └── nginx-site.conf         # reverse proxy + TLS côté serveur
├── docs/                       # copie des documents du projet
├── .clinerules                 # règles pour l'assistant IA local (Cline)
├── .gitleaks.toml
├── sonar-project.properties
└── README.md
```

## 5. Modèle de données

```mermaid
erDiagram
    USERS ||--o{ PROJECTS : cree
    USERS ||--o{ PROVIDER_CREDENTIALS : enregistre
    USERS ||--o{ REFRESH_TOKENS : detient
    PROJECTS ||--o{ REPOSITORIES : contient
    PROVIDER_CREDENTIALS |o--o{ REPOSITORIES : accede
    REPOSITORIES ||--o{ SYNC_JOBS : historise
    REPOSITORIES ||--o{ WEBHOOK_DELIVERIES : recoit
    REPOSITORIES ||--o{ COMMITS : contient
    REPOSITORIES ||--o{ PULL_REQUESTS : contient
    PULL_REQUESTS ||--o{ REVIEWS : recoit
    REPOSITORIES ||--o{ PIPELINE_RUNS : contient
    REPOSITORIES ||--o{ DEPLOYMENTS : contient
    REPOSITORIES ||--o{ RELEASES : contient
    REPOSITORIES ||--o{ ISSUES : contient
    REPOSITORIES ||--o{ BRANCHES : contient
    USERS {
        uuid id PK
        text email UK
        bool email_confirmed
        text password_hash
        text first_name
        text last_name
        text phone
        text job_title
        text company_name
        text company_industry
        text company_size
        text company_country
        text company_city
        text company_address
        text company_website
        text company_legal_id
        timestamptz created_at
    }
    PROJECTS {
        uuid id PK
        uuid user_id FK
        text name
        text description
        text status
        timestamptz created_at
    }
    PROVIDER_CREDENTIALS {
        uuid id PK
        uuid user_id FK
        text provider
        text host_url
        text external_login
        text encrypted_token
        text status
    }
    REFRESH_TOKENS {
        uuid id PK
        uuid user_id FK
        text token_hash
        timestamptz expires_at
        timestamptz revoked_at
    }
    REPOSITORIES {
        uuid id PK
        uuid project_id FK
        uuid credential_id FK
        text provider
        text host_url
        bool is_self_hosted
        text external_id
        text full_path
        text web_url
        text default_branch
        bool is_private
        text sync_mode
        text webhook_id
        text webhook_secret_enc
        timestamptz last_synced_at
    }
    SYNC_JOBS {
        uuid id PK
        uuid repository_id FK
        text trigger
        text status
        timestamptz started_at
        timestamptz finished_at
        text error
        jsonb stats
    }
    WEBHOOK_DELIVERIES {
        uuid id PK
        uuid repository_id FK
        text delivery_id UK
        text event_type
        timestamptz received_at
    }
    COMMITS {
        bigint id PK
        uuid repository_id FK
        text sha
        text author_login
        text author_name
        timestamptz authored_at
        int additions
        int deletions
        bool on_default_branch
    }
    PULL_REQUESTS {
        bigint id PK
        uuid repository_id FK
        int number
        text title
        text state
        text source_branch
        text target_branch
        text author_login
        int additions
        int deletions
        timestamptz created_at
        timestamptz first_commit_at
        timestamptz first_review_at
        timestamptz merged_at
        timestamptz closed_at
    }
    REVIEWS {
        bigint id PK
        bigint pull_request_id FK
        text reviewer_login
        text state
        timestamptz submitted_at
    }
    PIPELINE_RUNS {
        bigint id PK
        uuid repository_id FK
        text external_id
        text name
        text branch
        text conclusion
        timestamptz started_at
        timestamptz finished_at
    }
    DEPLOYMENTS {
        bigint id PK
        uuid repository_id FK
        text external_id
        text environment
        text status
        text sha
        timestamptz created_at
    }
    RELEASES {
        bigint id PK
        uuid repository_id FK
        text tag_name
        bool is_prerelease
        timestamptz published_at
    }
    ISSUES {
        bigint id PK
        uuid repository_id FK
        int number
        text state
        text labels
        timestamptz created_at
        timestamptz closed_at
    }
    BRANCHES {
        bigint id PK
        uuid repository_id FK
        text name
        timestamptz last_commit_at
    }
```

### 5.1 Notes de conception

- Clés `uuid` pour les entités exposées dans les URL (pas d'énumération possible), `bigint` identité pour les tables d'événements volumineuses.
- Contraintes d'unicité = idempotence : l'insertion utilise `INSERT ... ON CONFLICT (...) DO UPDATE` (via `ExecuteSqlRaw` ou la bibliothèque `EFCore.BulkExtensions` **[HYP]**).
- Les informations de l'entreprise sont des colonnes de `users` (*owned type* EF Core `CompanyInfo`), car l'entreprise n'est pas un compte.
- `provider_credentials(user_id, host_url)` est unique : un jeton par hébergeur et par utilisateur, réutilisé par tous ses projets sur cet hébergeur.
- `repositories.project_id` : un dépôt par projet au MVP (contrainte applicative), plusieurs plus tard sans migration lourde.
- `sync_jobs.stats` (JSONB) garde le nombre d'éléments collectés par ressource.
- Table `sync_cursors(repository_id, resource, last_updated_at)` **[HYP]** pour mémoriser où reprendre chaque ressource.
- Index : `(repository_id, authored_at)` sur commits, `(repository_id, merged_at)` sur pull_requests, `(repository_id, branch, finished_at)` sur pipeline_runs, `(repository_id, created_at)` sur deployments et issues.

### 5.2 Règle d'accès

```text
peutAccéder(user, project) = project.UserId == user.Id
```

Toutes les requêtes EF Core sur les projets passent par un filtre global (`HasQueryFilter`) basé sur l'utilisateur courant, pour qu'un oubli dans un contrôleur ne puisse pas exposer les données d'un autre utilisateur. Un projet d'un autre utilisateur renvoie 404.

## 6. Parcours et flux

### 6.1 Carte des écrans

```mermaid
flowchart LR
    L[Accueil public] --> R[Inscription : personnel + entreprise]
    L --> LG[Connexion]
    R --> CK[Vérifiez votre e-mail]
    CK -->|lien e-mail| CF[Compte confirmé]
    CF --> LG
    LG --> D[Mes projets]
    D --> NP[Nouveau projet : nom, description]
    NP --> LK[Coller le lien du dépôt]
    LK --> DT{Public ?}
    DT -- Non --> TK[Saisir un jeton d'accès]
    DT -- Oui --> AN[Analyse en cours]
    TK --> AN
    AN --> DET[Tableau de bord du projet]
    D --> DET
    DET --> T1[Onglet DORA]
    DET --> T2[Onglet Activité]
    DET --> T3[Onglet PR/MR et revues]
    DET --> T4[Onglet CI/CD]
    DET --> T5[Onglet Synchronisations]
    D --> PR[Profil : personnel + entreprise]
    D --> JT[Mes jetons d'accès]
```

### 6.2 Inscription et confirmation

```mermaid
sequenceDiagram
    actor V as Visiteur
    participant F as Frontend React
    participant API as API ASP.NET Core
    participant DB as PostgreSQL
    participant M as Service e-mail
    V->>F: Remplit le formulaire (section personnelle + section entreprise)
    F->>API: POST /api/v1/auth/register
    API->>API: Valide les deux sections (FluentValidation)
    API->>DB: Crée User + CompanyInfo (EmailConfirmed = false)
    API->>API: Génère un jeton de confirmation (24 h)
    API->>M: Envoie l'e-mail avec le lien
    API-->>F: 201 Created
    F-->>V: "Vérifiez votre boîte mail"
    V->>F: Clique sur le lien /confirm-email?userId&token
    F->>API: POST /api/v1/auth/confirm-email
    API->>DB: EmailConfirmed = true
    API-->>F: 200 OK
    F-->>V: "Compte activé, vous pouvez vous connecter"
```

### 6.3 Connexion et rafraîchissement du jeton

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant F as Frontend
    participant API as API
    participant DB as PostgreSQL
    U->>F: e-mail + mot de passe
    F->>API: POST /auth/login
    API->>DB: Vérifie hachage, EmailConfirmed, verrouillage
    API->>DB: Enregistre le hachage du refresh token
    API-->>F: accessToken (15 min) + refreshToken (cookie HttpOnly, 7 j)
    Note over F: accessToken gardé en mémoire uniquement
    F->>API: GET /repositories (Bearer accessToken)
    API-->>F: 200
    F->>API: GET ... (accessToken expiré)
    API-->>F: 401
    F->>API: POST /auth/refresh (cookie)
    API->>DB: Révoque l'ancien, crée un nouveau refresh token
    API-->>F: nouvel accessToken
    F->>API: Rejoue la requête
```

**[HYP]** Le refresh token est envoyé dans un cookie `HttpOnly; Secure; SameSite=Strict` pour le protéger du XSS.

### 6.4 Détection du lien

```mermaid
flowchart TD
    S([Lien collé]) --> N[Normaliser : https, retirer .git, /tree/..., convertir SSH]
    N --> H{Hôte ?}
    H -- github.com --> GH[GitHub]
    H -- gitlab.com --> GL[GitLab]
    H -- bitbucket.org --> BB[Bitbucket Cloud]
    H -- autre --> PR[Sonder l'instance]
    PR --> P1{GET /api/v4/version ou /api/v4/projects/chemin répond comme GitLab ?}
    P1 -- Oui --> GLS[GitLab auto-hébergé]
    P1 -- Non --> P2{GET /api/v3/meta répond ?}
    P2 -- Oui --> GHE[GitHub Enterprise Server]
    P2 -- Non --> P3{Gitea, Bitbucket Data Center, Azure DevOps ?}
    P3 -- Oui --> NS[Reconnu, pas encore pris en charge]
    P3 -- Non --> KO[Lien non reconnu]
    GH --> A{L'API répond sans jeton ?}
    GL --> A
    BB --> A
    GLS --> A
    GHE --> A
    A -- Oui --> PUB[Public : analyser]
    A -- Non --> TOK[Privé : demander un jeton]
    TOK --> B{Accès avec le jeton ?}
    B -- Oui --> PRIV[Privé : analyser]
    B -- Non --> ERR[Introuvable ou droits insuffisants]
```

Exemples de normalisation :

| Lien collé | Résultat |
|---|---|
| `https://github.com/dotnet/aspnetcore/tree/main/src` | GitHub, `dotnet/aspnetcore` |
| `git@github.com:dotnet/aspnetcore.git` | GitHub, `dotnet/aspnetcore` |
| `https://gitlab.com/gitlab-org/gitlab-runner/-/merge_requests` | GitLab, `gitlab-org/gitlab-runner` |
| `https://gitlab.entreprise.ma/equipe/api/backend.git` | GitLab auto-hébergé, `equipe/api/backend` (sous-groupes acceptés) |
| `https://bitbucket.org/atlassian/python-bitbucket/src/master/` | Bitbucket, workspace `atlassian`, dépôt `python-bitbucket` |
| `https://github.entreprise.ma/org/app` | GitHub Enterprise Server, API `https://github.entreprise.ma/api/v3` |

Sécurité du sondage (anti-SSRF) : HTTPS uniquement, port 443, résolution DNS puis refus des adresses privées, locales et de métadonnées cloud, délai 5 s, aucune redirection suivie vers une adresse refusée, résultat mis en cache par hôte.

### 6.5 Fourniture d'un jeton (dépôt privé)

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant F as Frontend
    participant API as API
    participant P as Fournisseur
    participant DB as PostgreSQL
    F-->>U: "Ce dépôt est privé : collez un jeton d'accès" + guide
    U->>F: Colle le jeton
    F->>API: POST /projects/{id}/repository {url, token}
    API->>P: GET /user (identité, droits)
    API->>P: GET dépôt avec le jeton
    alt Accès accordé
        API->>API: Chiffre le jeton (Data Protection)
        API->>DB: ProviderCredential(user, hôte) créé ou mis à jour
        API-->>F: 202 (analyse lancée)
    else Refusé
        API-->>F: 422 introuvable ou droits insuffisants
    end
```

Droits minimaux à indiquer dans le guide :

| Fournisseur | Type de jeton | Lecture seule | Pour le temps réel (webhook) |
|---|---|---|---|
| GitHub / GHES | *Fine-grained PAT* | Contents, Metadata, Pull requests, Issues, Actions, Deployments (lecture) | + Webhooks (lecture/écriture) |
| GitHub / GHES | *Classic PAT* | `repo` | + `admin:repo_hook` |
| GitLab / auto-hébergé | *Personal* ou *Project Access Token* | `read_api` | `api` (rôle Maintainer) |
| Bitbucket Cloud | *Repository Access Token* ou *API token* (les *app passwords* sont dépréciés) | Repositories, Pull requests, Pipelines, Issues (lecture) | + Webhooks (lecture/écriture) |

### 6.6 Création d'un projet et analyse

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant F as Frontend
    participant API as API
    participant P as Fournisseur détecté
    participant Q as Hangfire
    participant DB as PostgreSQL
    U->>F: Nouveau projet (nom, description)
    F->>API: POST /api/v1/projects
    API->>DB: Project (VIDE)
    API-->>F: 201
    U->>F: Colle le lien du dépôt
    F->>API: POST /api/v1/projects/{id}/repository/detect {url}
    API->>API: Normalise le lien, identifie l'hôte
    API->>P: Sonde l'API sans jeton
    alt Dépôt public
        P-->>API: 200 métadonnées
        API-->>F: fournisseur, public, aucun jeton requis
    else Privé ou inexistant
        P-->>API: 401 / 403 / 404
        API-->>F: fournisseur, jeton requis (+ guide de création)
        U->>F: Colle son jeton
    end
    F->>API: POST /api/v1/projects/{id}/repository {url, token?}
    API->>P: GET dépôt (avec jeton si fourni)
    P-->>API: id, branche par défaut, visibilité
    API->>DB: Repository + ProviderCredential chiffré + SyncJob(PENDING), Project = EN_ANALYSE
    opt Jeton avec droits d'administration
        API->>P: Crée le webhook (URL publique + secret)
    end
    API->>Q: Enfile FullSync(repoId)
    API-->>F: 202 Accepted (jobId)
    Q->>P: Pagination commits, PR/MR, revues, pipelines, déploiements, releases, tickets
    Q->>DB: UPSERT des événements, Project = PRÊT
    F->>API: GET /api/v1/sync-jobs/{id} (toutes les 2 s)
    API-->>F: SUCCESS
    F-->>U: Affiche le tableau de bord du projet
```

## 7. Synchronisation et webhooks

### 7.1 Plusieurs déclencheurs, un seul code

```mermaid
flowchart LR
    W[Webhook reçu] --> Q[(File Hangfire)]
    M[Bouton Resynchroniser] --> Q
    H[Toutes les heures : projets sans webhook] --> Q
    N[Chaque nuit 03:00 UTC : tous les projets] --> Q
    A[Lien ajouté au projet] --> Q
    Q --> S[SyncOrchestrator.RunAsync repoId, mode]
    S --> P[IGitProvider]
    S --> DB[(PostgreSQL)]
```

### 7.2 Réception d'un webhook

```mermaid
sequenceDiagram
    participant P as GitHub / GitLab / Bitbucket
    participant API as API /api/v1/webhooks/{provider}/{repoId}
    participant DB as PostgreSQL
    participant Q as Hangfire
    P->>API: POST événement (push, PR/MR, pipeline...)
    API->>DB: Charge le dépôt et son secret
    API->>API: Vérifie la signature HMAC / le jeton
    alt Signature invalide
        API-->>P: 401 Unauthorized
    else Livraison déjà traitée
        API-->>P: 200 OK (ignorée)
    else Valide
        API->>DB: Enregistre WebhookDelivery
        API->>Q: Enfile IncrementalSync(repoId, type)
        API-->>P: 202 Accepted
    end
```

Vérification de signature GitHub (extrait) :

```csharp
var expected = "sha256=" + Convert.ToHexString(
    HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
var received = request.Headers["X-Hub-Signature-256"].ToString();
bool ok = CryptographicOperations.FixedTimeEquals(
    Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(received));
```

GitLab : comparer en temps constant l'en-tête `X-Gitlab-Token` au secret du dépôt. Bitbucket Cloud : même calcul HMAC-SHA256 que GitHub, sur l'en-tête `X-Hub-Signature` ; déduplication avec `X-Request-UUID`.

**Anti-rafale** **[HYP]** : si 10 pushes arrivent en une minute, on ne lance pas 10 synchronisations. Le job est enfilé avec un délai de 30 secondes et un verrou par dépôt (`DisableConcurrentExecution` de Hangfire) ; les déclenchements suivants pendant ce délai sont ignorés.

### 7.3 États d'un travail

```mermaid
stateDiagram-v2
    [*] --> PENDING : création
    PENDING --> RUNNING : pris en charge par un worker
    RUNNING --> SUCCESS : toutes les ressources collectées
    RUNNING --> PARTIAL : quota atteint ou ressource secondaire en échec
    RUNNING --> FAILED : jeton révoqué, dépôt introuvable, instance injoignable, 3 échecs réseau
    PARTIAL --> PENDING : reprise après réinitialisation du quota
    FAILED --> PENDING : resynchronisation manuelle
    SUCCESS --> [*]
```

### 7.4 Particularités par fournisseur

| Sujet | GitHub / GHES | GitLab / auto-hébergé | Bitbucket Cloud |
|---|---|---|---|
| Pagination | En-tête `Link` | En-têtes `X-Next-Page` / `Link` | Champ `next` dans le JSON |
| Incrémental commits | `since=` | `since=` | Pas de filtre date : arrêt au premier sha déjà connu |
| Statistiques de commit | Détail par commit | `with_stats=true` | `/diffstat/{sha}` (coûteux : limité à la première page en collecte initiale **[HYP]**) |
| Releases | Releases | Releases | Tags uniquement |
| Tickets | Issues | Issues | Issues si activées, sinon N/A (souvent Jira) |
| Déploiements | Deployments + statuts | Deployments + environnements | Deployments + environnements Pipelines |

### 7.5 Algorithme

```mermaid
flowchart TD
    S([Début]) --> A[Charger dépôt + jeton déchiffré]
    A --> B{Dépôt accessible ?}
    B -- Non --> F1[Statut FAILED, projet = ACCÈS_PERDU] --> E([Fin])
    B -- Oui --> C[Lire le curseur de dernière synchronisation]
    C --> D[Pour chaque ressource : commits, PR/MR, revues, pipelines, déploiements, releases, tickets, branches]
    D --> G[Appeler l'API page par page depuis le curseur]
    G --> H{Quota restant suffisant ?}
    H -- Non --> P1[Statut PARTIAL + reprise planifiée à l'heure de réinitialisation] --> E
    H -- Oui --> I[Normaliser en UTC, retirer les e-mails, UPSERT]
    I --> J{Autre page ?}
    J -- Oui --> G
    J -- Non --> K{Autre ressource ?}
    K -- Oui --> D
    K -- Non --> L[Mettre à jour le curseur et LastSyncedAt]
    L --> M[Invalider le cache des métriques]
    M --> N[Statut SUCCESS, projet = PRÊT] --> E
```

### 7.6 Développement local des webhooks

Les fournisseurs doivent joindre l'API depuis Internet. En local :

```bash
ngrok http 5080                 # donne une URL https://xxxx.ngrok-free.app
# puis dans appsettings.Development.json ou les user-secrets :
# App__PublicBaseUrl = https://xxxx.ngrok-free.app
```

L'URL change à chaque redémarrage de la version gratuite de ngrok : utiliser le bouton « Réinstaller le webhook » de la page du dépôt, ou un domaine statique gratuit ngrok.

## 8. Moteur de métriques

### 8.1 Pipeline de calcul

```mermaid
flowchart LR
    REQ[GET /projects/id/metrics/dora?from&to] --> CACHE{En cache ?}
    CACHE -- Oui --> RES[Réponse]
    CACHE -- Non --> SRC[Choisir la source de déploiement]
    SRC --> CALC[Calculer DF, CLT, CFR, FDRT, DRR]
    CALC --> THR[Appliquer les seuils RG-14]
    THR --> LVL[Classer Elite / High / Medium / Low]
    LVL --> PUT[Mettre en cache 5 min]
    PUT --> RES
```

### 8.2 Choix de la source de déploiement

```mermaid
flowchart TD
    A{Déploiements vers un environnement production réussis ?} -- Oui --> D[Source DEPLOYMENTS, badge DIRECT]
    A -- Non --> B{Releases publiées hors brouillon et pré-version ?}
    B -- Oui --> R[Source RELEASES, badge PROXY]
    B -- Non --> C{Pipelines réussis nommés deploy ou release sur la branche par défaut ?}
    C -- Oui --> P[Source PIPELINES, badge PROXY]
    C -- Non --> U[UNAVAILABLE : aucun événement de livraison]
```

### 8.3 Formules

| Métrique | Formule | Seuil minimal |
|---|---|---|
| Deployment Frequency | `N_deploiements / (jours / 7)` par semaine | 1 événement |
| Change Lead Time | DIRECT : `médiane(deploy.created_at − commit.authored_at)` pour les commits entre deux déploiements. PROXY : `médiane(pr.merged_at − pr.first_commit_at)` sur la branche par défaut | 3 |
| Change Failure Rate | DIRECT : `déploiements en échec / total`. PROXY : `pipelines en échec / (échecs + succès)` sur la branche par défaut | 5 |
| Failed Deployment Recovery Time | `médiane(prochain succès − échec)` (même environnement ou même workflow) | 3 |
| Deployment Rework Rate | `PR fusionnées revert/hotfix / PR fusionnées` (ou déploiements hotfix / total) | 5 |

### 8.4 Format de réponse

```json
{
  "projectId": "8d1c...",
  "from": "2026-11-13T00:00:00Z",
  "to": "2026-12-13T00:00:00Z",
  "deploymentSource": "RELEASES",
  "metrics": [
    { "key": "deploymentFrequency", "value": 2.5, "unit": "per_week",
      "basis": "PROXY", "level": "HIGH", "events": 11, "required": 1, "reason": null },
    { "key": "changeLeadTime", "value": 19.4, "unit": "hours",
      "basis": "PROXY", "level": "ELITE", "events": 23, "required": 3, "reason": null },
    { "key": "changeFailureRate", "value": null, "unit": "percent",
      "basis": "UNAVAILABLE", "level": null, "events": 0, "required": 5, "reason": "Aucun pipeline CI détecté" }
  ]
}
```

### 8.5 KPI d'activité (MVP)

Commits (total, par semaine, carte jour × heure, taille, churn) ; contributeurs (actifs, répartition, équilibre, bus factor, jours actifs) ; PR/MR (ouvertes, fusionnées, temps de cycle, première revue, revue → fusion, taille, sans revue) ; branches (total, inactives) ; CI (taux de succès, durée médiane, volume) ; tickets (ouverts/fermés, délai de résolution, bugs) ; releases (nombre, intervalle). Formules détaillées : cahier des charges, section 10.2.

## 9. API REST

Préfixe `/api/v1`. Documentation interactive générée par OpenAPI sur `/scalar` (ou `/swagger`) en développement. Liste complète : cahier des charges, section 14.

| Groupe | Routes principales |
|---|---|
| Authentification | `/auth/register`, `/auth/confirm-email`, `/auth/login`, `/auth/refresh`, `/auth/logout`, `/auth/forgot-password`, `/auth/reset-password` |
| Profil | `GET/PUT/DELETE /me` |
| Projets | `GET/POST /projects`, `GET/PATCH/DELETE /projects/{id}` |
| Lien du dépôt | `POST /projects/{id}/repository/detect`, `POST/PUT /projects/{id}/repository`, `POST /projects/{id}/repository/webhook` |
| Synchronisation | `POST /projects/{id}/sync`, `GET /projects/{id}/sync-jobs`, `GET /sync-jobs/{id}` |
| Métriques | `GET /projects/{id}/metrics/dora`, `/metrics/activity`, `/metrics/timeseries` |
| Jetons | `GET /credentials`, `PUT/DELETE /credentials/{id}` |
| Webhooks | `POST /webhooks/github/{repoId}`, `/webhooks/gitlab/{repoId}`, `/webhooks/bitbucket/{repoId}` |

Erreurs au format Problem Details :

```json
{
  "type": "https://flowlens.dev/errors/repository-already-added",
  "title": "Ce dépôt est déjà ajouté.",
  "status": 409,
  "traceId": "00-4bf9..."
}
```

## 10. Frontend

| Sujet | Choix |
|---|---|
| Routage | React Router ; routes protégées par un composant `RequireAuth`. |
| Données serveur | TanStack Query (cache, rafraîchissement, interrogation périodique d'un travail de synchronisation toutes les 2 s). |
| Formulaires | React Hook Form + Zod (mêmes règles que le backend). |
| Client HTTP | `fetch` encapsulé : ajoute le Bearer, gère le 401 → `/auth/refresh` → rejoue. |
| UI | Tailwind CSS + shadcn/ui ; badges colorés DIRECT / PROXY / N/A. |
| Graphiques | Recharts : courbes (commits/semaine), barres (contributeurs), carte de chaleur, jauges DORA. |
| Types | Générés depuis l'OpenAPI (`openapi-typescript`) **[HYP]**. |

Pages principales :

| Page | Contenu |
|---|---|
| Inscription | Deux sections obligatoires sur la même page : « Vos informations » et « Votre entreprise » ; validation Zod en direct. |
| Mes projets | Cartes : nom, logo du fournisseur détecté, badge public/privé, état (VIDE, EN_ANALYSE, PRÊT, ERREUR, ACCÈS_PERDU), dernière synchro, DF et lead time. Bouton « Nouveau projet ». |
| Nouveau projet | Étape 1 : nom + description. Étape 2 : champ « Lien du dépôt » ; dès la saisie, appel à `/detect` et affichage du fournisseur reconnu. Étape 3 (si privé) : champ jeton + guide propre au fournisseur, ou choix d'un jeton déjà enregistré pour cet hébergeur. |
| Tableau de bord du projet | En-tête (nom, fournisseur, lien, mode temps réel/planifié, dernière synchro, Resynchroniser), sélecteur de période, 5 cartes DORA, onglets Activité, PR/MR, CI/CD, Tickets, Synchronisations, Paramètres (renommer, changer le lien, supprimer). |
| Profil | Informations personnelles, informations de l'entreprise, mot de passe, jetons enregistrés, suppression du compte. |

## 11. Sécurité

| Menace | Contre-mesure |
|---|---|
| Vol de mot de passe | Hachage Identity, verrouillage, rate limiting sur `/auth`. |
| Vol de jeton fournisseur en base | Chiffrement Data Protection ; clés de chiffrement stockées hors de la base (dossier protégé ou variable). |
| XSS | React échappe par défaut ; CSP ; access token en mémoire, refresh en cookie HttpOnly. |
| CSRF | Cookie `SameSite=Strict`, endpoint refresh seul à utiliser le cookie. |
| Faux webhooks | Signature HMAC / jeton secret par dépôt, comparaison en temps constant. |
| Accès aux projets d'un autre utilisateur | Filtre global EF Core par utilisateur + 404 + tests d'isolation. |
| SSRF via le lien collé | Détecteur : HTTPS seulement, refus des IP privées/locales/métadonnées, délai 5 s, pas de redirection vers ces adresses. |
| Injection SQL | EF Core paramétré ; SQL brut uniquement avec paramètres. |
| Secrets dans Git | Gitleaks + push protection GitHub ; `.env` et `appsettings.*.local.json` ignorés. |
| Dépendances vulnérables | Dependabot, CodeQL, Trivy. |

## 12. CI/CD avec GitHub Actions

### 12.1 Expliqué simplement

GitHub Actions est un « robot » intégré à GitHub. On lui écrit une recette (un fichier YAML dans `.github/workflows/`). À chaque fois que quelqu'un pousse du code ou ouvre une pull request, GitHub démarre une machine virtuelle Linux neuve, récupère le code et exécute la recette : compiler, lancer les tests, analyser la sécurité, construire les images, déployer. Si une étape échoue, la PR affiche une croix rouge et on ne peut pas fusionner. Si tout passe, coche verte.

```mermaid
flowchart LR
    DEV[Développeur : git push] --> GH[GitHub]
    GH -->|événement push / pull_request| ACT[GitHub Actions]
    ACT --> VM[Machine virtuelle Ubuntu neuve]
    VM --> S1[1. checkout du code]
    S1 --> S2[2. installer .NET / Node]
    S2 --> S3[3. build]
    S3 --> S4[4. tests]
    S4 --> RES{Tout est vert ?}
    RES -- Oui --> OK[Coche verte sur la PR, fusion autorisée]
    RES -- Non --> KO[Croix rouge, logs consultables dans l'onglet Actions]
```

Vocabulaire : **workflow** (le fichier), **on** (le déclencheur), **job** (un groupe d'étapes sur une machine), **step** (une commande ou une action réutilisable `uses:`), **runner** (la machine), **secrets** (mots de passe chiffrés dans *Settings → Secrets and variables → Actions*), **environment** (staging/production avec approbation). Gratuit et illimité pour un dépôt public ; 2 000 minutes/mois pour un dépôt privé avec un compte gratuit.

### 12.2 Pipeline complet

```mermaid
flowchart LR
    A[Push ou Pull Request] --> B[Job backend<br/>restore, build, tests, couverture]
    A --> C[Job frontend<br/>npm ci, lint, tests, build]
    A --> S[Job sécurité<br/>Gitleaks, CodeQL, SonarQube Cloud]
    B --> D{Branche main ?}
    C --> D
    S --> D
    D -- Non --> X[Fin : statut affiché sur la PR]
    D -- Oui --> E[Build des images Docker]
    E --> T[Scan Trivy des images]
    T --> E2[Push vers GHCR]
    E2 --> F[Déploiement staging via SSH]
    F --> G{Tag v* publié ?}
    G -- Oui --> H[Approbation manuelle]
    H --> I[Déploiement production]
    G -- Non --> Y[Fin]
```

### 12.3 `ci.yml` (squelette)

```yaml
name: CI
on:
  push:
    branches: [main]
  pull_request:

jobs:
  backend:
    runs-on: ubuntu-latest
    services:
      postgres:
        image: postgres:16-alpine
        env:
          POSTGRES_PASSWORD: postgres
        ports: ["5432:5432"]
        options: >-
          --health-cmd pg_isready --health-interval 5s --health-timeout 5s --health-retries 10
    defaults:
      run:
        working-directory: backend
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: "10.0.x"
      - run: dotnet restore
      - run: dotnet build --no-restore -c Release
      - run: dotnet format --verify-no-changes --no-restore
      - run: dotnet test --no-build -c Release --collect:"XPlat Code Coverage" --logger trx
        env:
          ConnectionStrings__Default: Host=localhost;Database=flowlens_test;Username=postgres;Password=postgres
      - uses: actions/upload-artifact@v4
        if: always()
        with:
          name: backend-test-results
          path: backend/**/TestResults/**

  frontend:
    runs-on: ubuntu-latest
    defaults:
      run:
        working-directory: frontend
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-node@v4
        with:
          node-version: 22
          cache: npm
          cache-dependency-path: frontend/package-lock.json
      - run: npm ci
      - run: npm run lint
      - run: npm run test -- --run
      - run: npm run build
```

### 12.4 `cd.yml` (squelette, activé à réception des serveurs)

```yaml
name: CD
on:
  push:
    branches: [main]
    tags: ["v*"]

permissions:
  contents: read
  packages: write

jobs:
  images:
    runs-on: ubuntu-latest
    strategy:
      matrix:
        service: [backend, frontend]
    steps:
      - uses: actions/checkout@v4
      - uses: docker/login-action@v3
        with:
          registry: ghcr.io
          username: ${{ github.actor }}
          password: ${{ secrets.GITHUB_TOKEN }}
      - uses: docker/build-push-action@v6
        with:
          context: ${{ matrix.service }}
          load: true
          tags: ghcr.io/${{ github.repository }}/${{ matrix.service }}:${{ github.sha }}
      - uses: aquasecurity/trivy-action@0.28.0
        with:
          image-ref: ghcr.io/${{ github.repository }}/${{ matrix.service }}:${{ github.sha }}
          severity: CRITICAL,HIGH
          exit-code: "1"
          ignore-unfixed: true
      - run: docker push ghcr.io/${{ github.repository }}/${{ matrix.service }}:${{ github.sha }}

  deploy-staging:
    needs: images
    runs-on: ubuntu-latest
    environment: staging
    steps:
      - uses: appleboy/ssh-action@v1
        with:
          host: ${{ secrets.STAGING_HOST }}
          username: ${{ secrets.STAGING_USER }}
          key: ${{ secrets.STAGING_SSH_KEY }}
          script: /opt/flowlens/deploy.sh ${{ github.sha }}

  deploy-production:
    if: startsWith(github.ref, 'refs/tags/v')
    needs: deploy-staging
    runs-on: ubuntu-latest
    environment: production   # approbation manuelle configurée sur l'environnement
    steps:
      - uses: appleboy/ssh-action@v1
        with:
          host: ${{ secrets.PROD_HOST }}
          username: ${{ secrets.PROD_USER }}
          key: ${{ secrets.PROD_SSH_KEY }}
          script: /opt/flowlens/deploy.sh ${{ github.sha }}
```

Les versions des actions (`@v4`, `@0.28.0`…) sont à vérifier au moment de l'écriture ; Dependabot les mettra à jour ensuite.

### 12.5 Protection de la branche `main`

*Settings → Branches → Add rule* (ou *Rulesets*) : pull request obligatoire, 1 approbation, contrôles obligatoires `CI / backend`, `CI / frontend`, `Security / gitleaks`, `Security / codeql`, `SonarCloud`, historique linéaire, interdiction du push forcé.

## 13. DevSecOps

Objectif : socle actif pour la séance du **26/12/2026**.

```mermaid
flowchart LR
    C[Commit / PR] --> G[Gitleaks<br/>secrets]
    C --> Q[CodeQL<br/>SAST C# + TS]
    C --> SQ[SonarQube Cloud<br/>qualité + sécurité + couverture]
    C --> DB[Dependabot<br/>dépendances NuGet, npm, Actions]
    B[Build des images] --> T[Trivy<br/>vulnérabilités des images]
    G --> GATE{Contrôles obligatoires verts ?}
    Q --> GATE
    SQ --> GATE
    T --> GATE
    GATE -- Oui --> MERGE[Fusion / déploiement autorisés]
    GATE -- Non --> BLOCK[Bloqué]
```

| Outil | Fichier | Mise en place |
|---|---|---|
| Dependabot | `.github/dependabot.yml` | Écosystèmes `nuget` (backend), `npm` (frontend), `github-actions`, `docker` ; fréquence hebdomadaire. Activer *Dependabot alerts* dans *Settings → Code security*. |
| Secret scanning | Paramètre du dépôt | *Settings → Code security* : *Secret scanning* + *Push protection*. |
| Gitleaks | `security.yml` + `.gitleaks.toml` | Action `gitleaks/gitleaks-action@v2` sur chaque push (historique complet avec `fetch-depth: 0`). |
| CodeQL | `security.yml` | `github/codeql-action/init@v3` avec `languages: csharp, javascript-typescript`, puis `autobuild` (ou build manuel) et `analyze`. Résultats dans l'onglet *Security*. |
| SonarQube Cloud | `security.yml` + `sonar-project.properties` | Créer l'organisation sur sonarcloud.io avec le compte GitHub, importer le dépôt, ajouter le secret `SONAR_TOKEN`. Backend : `dotnet-sonarscanner begin/end` autour du build + tests (couverture OpenCover). Frontend : action `SonarSource/sonarqube-scan-action`. |
| Trivy | `cd.yml` | Scan de chaque image avant le push ; échec si CRITICAL/HIGH corrigeables. Option : `trivy fs` dans `security.yml` pour scanner les dépendances. |

**[HYP]** Le dépôt du projet est public : CodeQL et SonarQube Cloud sont alors gratuits. S'il doit rester privé, remplacer CodeQL par Semgrep (gratuit) et utiliser l'offre gratuite de SonarQube Cloud dans ses limites.

`security.yml` (squelette) :

```yaml
name: Security
on:
  push:
    branches: [main]
  pull_request:
  schedule:
    - cron: "0 4 * * 1"   # chaque lundi 04:00 UTC

permissions:
  contents: read
  security-events: write

jobs:
  gitleaks:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
        with:
          fetch-depth: 0
      - uses: gitleaks/gitleaks-action@v2
        env:
          GITHUB_TOKEN: ${{ secrets.GITHUB_TOKEN }}

  codeql:
    runs-on: ubuntu-latest
    strategy:
      matrix:
        language: [csharp, javascript-typescript]
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        if: matrix.language == 'csharp'
        with:
          dotnet-version: "10.0.x"
      - uses: github/codeql-action/init@v3
        with:
          languages: ${{ matrix.language }}
      - uses: github/codeql-action/autobuild@v3
      - uses: github/codeql-action/analyze@v3

  sonar-backend:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
        with:
          fetch-depth: 0
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: "10.0.x"
      - run: dotnet tool install --global dotnet-sonarscanner
      - working-directory: backend
        env:
          SONAR_TOKEN: ${{ secrets.SONAR_TOKEN }}
        run: |
          dotnet sonarscanner begin /k:"<org>_flowlens" /o:"<org>" \
            /d:sonar.host.url="https://sonarcloud.io" /d:sonar.token="$SONAR_TOKEN" \
            /d:sonar.cs.opencover.reportsPaths="**/coverage.opencover.xml"
          dotnet build -c Release
          dotnet test -c Release --collect:"XPlat Code Coverage" -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=opencover
          dotnet sonarscanner end /d:sonar.token="$SONAR_TOKEN"
```

## 14. Déploiement

```mermaid
flowchart TB
    subgraph GitHub
        R[Dépôt du projet] --> GA[GitHub Actions]
        GA --> REG[(GHCR<br/>images Docker)]
    end
    subgraph Serveur fourni par l'encadrant
        NG[Nginx + certificat TLS]
        C1[Conteneur flowlens-api]
        C2[Conteneur flowlens-web]
        PG[(PostgreSQL<br/>service système ou conteneur)]
    end
    GA -->|SSH : docker pull + docker run| C1
    GA -->|SSH : docker pull + docker run| C2
    REG -.-> C1
    REG -.-> C2
    NG --> C2
    NG --> C1
    C1 --> PG
```

L'encadrant a indiqué que Docker Compose n'est pas nécessaire. Le script `deploy/deploy.sh`, appelé par le pipeline via SSH, joue le même rôle :

```bash
#!/usr/bin/env bash
set -euo pipefail
TAG="$1"
REG="ghcr.io/<owner>/flowlens"

docker network inspect flowlens >/dev/null 2>&1 || docker network create flowlens

docker pull "$REG/backend:$TAG"
docker pull "$REG/frontend:$TAG"

docker rm -f flowlens-api flowlens-web 2>/dev/null || true

docker run -d --name flowlens-api --network flowlens --restart unless-stopped \
  --env-file /opt/flowlens/api.env -p 127.0.0.1:8080:8080 \
  -v /opt/flowlens/keys:/app/keys \
  "$REG/backend:$TAG"

docker run -d --name flowlens-web --network flowlens --restart unless-stopped \
  -p 127.0.0.1:3000:80 "$REG/frontend:$TAG"

curl -fsS --retry 10 --retry-delay 3 http://127.0.0.1:8080/health
```

Nginx (sur le serveur) termine le HTTPS (certificat Let's Encrypt via certbot), sert `/` vers `flowlens-web` et `/api` vers `flowlens-api`. Les migrations EF Core sont appliquées au démarrage de l'API (`Database.MigrateAsync()`) **[HYP]** ou par un bundle de migration exécuté par `deploy.sh`.

Variante sans Docker : `dotnet publish -c Release -r linux-x64 --self-contained` → copie par `scp` → service `systemd` ; `npm run build` → copie du dossier `dist/` dans `/var/www/flowlens`.

## 15. Configuration et variables d'environnement

| Variable | Exemple | Rôle |
|---|---|---|
| `ConnectionStrings__Default` | `Host=localhost;Database=flowlens;Username=flowlens;Password=***` | Base PostgreSQL |
| `Jwt__Issuer`, `Jwt__Audience` | `flowlens` | Émetteur / audience JWT |
| `Jwt__SigningKey` | 64 caractères aléatoires | Signature des JWT |
| `Jwt__AccessTokenMinutes` | `15` | Durée de l'access token |
| `Jwt__RefreshTokenDays` | `7` | Durée du refresh token |
| `App__PublicBaseUrl` | `https://flowlens.exemple.ma` | URL publique (liens e-mail, webhooks) |
| `Providers__GitHubPublicToken` | `github_pat_***` | Jeton technique de la plateforme pour lire les dépôts publics GitHub (5 000 req/h) |
| `Detection__ProbeTimeoutSeconds` | `5` | Délai maximal de sondage d'une instance auto-hébergée |
| `Sync__HourlyCron` | `0 * * * *` | Resynchronisation des projets sans webhook |
| `App__FrontendUrl` | `https://flowlens.exemple.ma` | CORS + liens de confirmation |
| `Smtp__Host`, `Smtp__Port`, `Smtp__User`, `Smtp__Password`, `Smtp__From` | `localhost`, `1025` (Mailpit) | Envoi d'e-mails |
| `DataProtection__KeysPath` | `/app/keys` | Clés de chiffrement des jetons (volume persistant) |
| `Sync__NightlyCron` | `0 3 * * *` | Resynchronisation nocturne |
| `Sync__InitialHistoryMonths` | `12` | Limite de la première collecte |

En local : `dotnet user-secrets` (jamais de secret dans `appsettings.json`). En CI : *GitHub Secrets*. Sur le serveur : fichier `/opt/flowlens/api.env` lisible uniquement par root.

## 16. Mise en route locale

Prérequis : .NET SDK 10, Node.js 22, PostgreSQL 16, Git, Mailpit (binaire unique), ngrok (pour les webhooks).

```bash
# 1. Base de données
createdb flowlens

# 2. Backend
cd backend
dotnet user-secrets --project src/FlowLens.Api set "Jwt:SigningKey" "$(openssl rand -hex 32)"
dotnet user-secrets --project src/FlowLens.Api set "ConnectionStrings:Default" "Host=localhost;Database=flowlens;Username=postgres;Password=postgres"
dotnet ef database update --project src/FlowLens.Infrastructure --startup-project src/FlowLens.Api
dotnet run --project src/FlowLens.Api          # http://localhost:5080, docs sur /scalar

# 3. E-mails de test
mailpit                                          # interface sur http://localhost:8025

# 4. Frontend
cd ../frontend
npm install
npm run dev                                      # http://localhost:5173

# 5. Webhooks (optionnel)
ngrok http 5080
```

## 17. Conventions de travail

| Sujet | Convention |
|---|---|
| Branches | `main` protégée ; `feature/<sujet>`, `fix/<sujet>`, `ci/<sujet>`, `docs/<sujet>`. |
| Commits | Conventional Commits : `feat(auth): confirmation par e-mail`. |
| Pull requests | Petites (< 400 lignes si possible), modèle de PR, 1 revue du coéquipier, CI + sécurité au vert. |
| Versions | SemVer ; tag `v0.1.0` à la séance 1, `v0.2.0` à la séance 2, `v1.0.0` à la séance 3 ; release GitHub à chaque tag. |
| Code C# | `dotnet format`, nullable activé, `TreatWarningsAsErrors` sur les projets principaux. |
| Code TS | ESLint + Prettier, `strict: true`. |
| Suivi | Cocher `03-etapes-de-realisation.md` à chaque tâche terminée (lien vers la PR). |
| Auto-mesure | Un projet « FlowLens » avec le lien de notre propre dépôt est créé dans l'application dès que l'analyse fonctionne. |

## 18. Planning

```mermaid
gantt
    title Planning FlowLens (décembre 2026)
    dateFormat  YYYY-MM-DD
    axisFormat  %d/%m
    section Phase 0 - Fondations
    Dépôt, solution .NET, React, CI           :p0, 2026-12-13, 2d
    section Phase 1 - Comptes
    Inscription, e-mail, connexion, profil     :p1, 2026-12-14, 3d
    Séance 1 (démo comptes + CI)               :milestone, m1, 2026-12-16, 0d
    section Phase 2 - Projets et GitHub/GitLab
    Projets, détection du lien, jetons         :p2, 2026-12-16, 2d
    Analyse GitHub + GitLab, KPI de base       :p3, 2026-12-17, 2d
    Séance 2 (démo projets + KPI)              :milestone, m2, 2026-12-19, 0d
    section Phase 3 - DORA, Bitbucket, auto-hébergé
    Métriques DORA, webhooks                   :p4, 2026-12-19, 3d
    Bitbucket, GitLab auto-hébergé, GHES       :p5, 2026-12-20, 3d
    section Phase 4 - DevSecOps et finitions
    DevSecOps (Dependabot, Gitleaks, CodeQL, Sonar, Trivy) :p6a, 2026-12-22, 3d
    Finitions, tests, CD, documentation        :p6, 2026-12-23, 3d
    Séance 3 (démo finale MVP)                 :milestone, m3, 2026-12-26, 0d
    section Après le MVP
    Objectifs bonus                            :p7, 2026-12-27, 14d
```

Détail des tâches : [`03-etapes-de-realisation.md`](03-etapes-de-realisation.md).
