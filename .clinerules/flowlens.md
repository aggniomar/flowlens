# Règles du projet FlowLens

Tu es l'assistant de développement d'un binôme d'étudiants (projet de fin d'année) qui construit **FlowLens**, une application web d'analyse de dépôts Git (métriques DORA et KPI). Réponds et commente en **français** ; le code, les noms de classes et les messages de commit sont en anglais.

## Format des outils (important pour les modèles locaux)

- Pour lire, écrire ou modifier un fichier, ou lancer une commande, utilise **uniquement** les balises d'outils XML de Cline. N'écris **jamais** un appel d'outil sous forme de JSON dans le texte.
- Un seul appel d'outil par message, puis attends le résultat.

## Méthode de travail (obligatoire)

1. La liste des tâches est `docs/03-etapes-de-realisation.md`. Avant toute chose, lis le tableau « Où en sommes-nous ? » et trouve la **première case non cochée** de la phase en cours.
2. Ne réalise **qu'une seule case à la fois**. Ne commence jamais la suivante sans que l'utilisateur le demande.
3. Commence par un court plan (fichiers à créer/modifier, commandes à lancer), puis exécute-le.
4. Une case n'est terminée que si `dotnet build` et `dotnet test` (backend) et/ou `npm run lint`, `npm run test` et `npm run build` (frontend) passent.
5. À la fin d'une case : coche-la (`- [ ]` → `- [x]`), mets à jour le tableau « Où en sommes-nous ? » (dernière tâche, prochaine tâche, date), et propose un message de commit Conventional Commits (`feat(auth): ...`, `fix(sync): ...`, `ci: ...`, `docs: ...`, `test: ...`).
6. En cas de doute sur une exigence, consulte `docs/01-cahier-des-charges.md` (exigences EF-xx, règles RG-xx) puis `docs/02-projet-detaille.md` (architecture). Si la réponse n'y est pas, **pose la question** au lieu d'inventer.
7. Si une commande échoue deux fois de la même façon, arrête-toi et explique le problème.

## Produit (résumé)

- Un seul type de compte. L'inscription exige **à la fois** les informations personnelles (prénom, nom, e-mail, mot de passe, téléphone, poste) et celles de l'entreprise (raison sociale, secteur, taille, pays, ville, adresse ; site web et identifiant légal optionnels). Confirmation par e-mail obligatoire avant connexion.
- Après connexion : la liste des **projets** de l'utilisateur. Un projet a un nom et contient le **lien** d'un dépôt (un seul au MVP).
- Le fournisseur est **détecté à partir du lien** : github.com, gitlab.com, bitbucket.org, ou instance auto-hébergée (GitLab self-managed, GitHub Enterprise Server) reconnue par sondage. Un jeton d'accès n'est demandé **que si le dépôt est privé**.
- Le backend collecte l'historique (commits, PR/MR, revues, pipelines, déploiements, releases/tags, tickets, branches), puis calcule les 5 métriques DORA (avec badge DIRECT / PROXY / INSUFFICIENT_DATA / UNAVAILABLE) et les KPI d'activité.
- Mise à jour par webhooks (signature vérifiée), resynchronisation horaire sans webhook, nocturne pour tous, et manuelle.
- **Pas** d'invitations, **pas** de partage entre utilisateurs : chaque utilisateur ne voit que ses projets.

## Pile technique

- Backend : **.NET 10**, ASP.NET Core Web API, C#, EF Core 10 + Npgsql, ASP.NET Core Identity + JWT (access 15 min, refresh 7 j en cookie HttpOnly), Hangfire (PostgreSQL), FluentValidation, Serilog, Polly, MailKit, OpenAPI + Scalar.
- Frontend : **React 19 + TypeScript + Vite**, React Router, TanStack Query, React Hook Form + Zod, Tailwind CSS + shadcn/ui, Recharts.
- Base de données : **PostgreSQL 16**.
- Tests : xUnit, FluentAssertions, NSubstitute, WireMock.Net, Testcontainers ; Vitest + Testing Library.
- CI/CD : GitHub Actions (`ci.yml`, `security.yml`, `cd.yml`), une image dans GHCR, déployée sur Azure App Service, **sans Docker Compose**.
- DevSecOps : Dependabot, Gitleaks ; prévus : CodeQL, SonarQube Cloud, Trivy.

## Architecture backend (Clean Architecture)

```text
backend/src/
  FlowLens.Domain/          entités, énumérations, règles pures — aucune dépendance
  FlowLens.Application/     cas d'utilisation, interfaces (IGitProvider, IRepositoryLinkDetector,
                            IEmailSender, ITokenProtector), DTO, validateurs, moteur de métriques
  FlowLens.Infrastructure/  EF Core, migrations, adaptateurs GitHub/GitLab/Bitbucket,
                            détecteur de lien, e-mail, chiffrement, jobs Hangfire
  FlowLens.Api/             contrôleurs, auth, webhooks, middlewares, Program.cs
backend/tests/
  FlowLens.UnitTests/  FlowLens.IntegrationTests/
frontend/src/
  api/  components/  features/{auth,projects,metrics,profile}/  pages/  routes.tsx
```

- Les dépendances pointent vers l'intérieur. **Aucune logique métier dans les contrôleurs.**
- Toute route d'API est sous `/api/v1`. Erreurs au format Problem Details.
- Chaque accès à un projet est filtré par l'utilisateur connecté (filtre global EF Core) ; un projet d'un autre utilisateur renvoie 404.

## Conventions de code

- C# : nullable activé, `async`/`await` avec `CancellationToken`, noms en anglais, `dotnet format` sans erreur. Une classe par fichier.
- TypeScript : `strict: true`, composants fonctionnels, oxlint + Prettier.
- Dates stockées en UTC. Médianes (pas moyennes) pour les durées. Une métrique non calculable vaut `null` avec un motif, **jamais 0**.
- Toute nouvelle logique a ses tests (en priorité : détecteur de lien, formules de métriques, vérification des signatures de webhook).
- N'ajoute pas de paquet NuGet/npm sans le dire et sans vérifier qu'il existe vraiment. N'invente pas de versions.

## Sécurité (non négociable)

- Aucun secret dans le code ni dans Git : `dotnet user-secrets` en local, variables d'environnement / GitHub Secrets ailleurs.
- Jetons des fournisseurs chiffrés (Data Protection), jamais renvoyés au frontend ni écrits dans les journaux.
- Webhooks : comparaison de signature en temps constant (`CryptographicOperations.FixedTimeEquals`).
- Détection de lien : HTTPS uniquement, refus des adresses IP privées/locales (anti-SSRF), délai 5 s.
- Ne lance jamais de commande destructive (`git push --force`, suppression de base de données, `rm -rf`) sans accord explicite.

## Autres fichiers de guidage
- `01-garde-fous.md` : ce qu'il ne faut jamais faire (toujours actif).
- `02-memory-bank.md` : lire/mettre à jour `memory-bank/` à chaque tâche.
- `backend-patterns.md` / `frontend-patterns.md` : modèles de code, chargés quand tu travailles dans `backend/` ou `frontend/`.
- Workflows (`/analyser-tache.md`, `/nouvelle-entite.md`, `/nouvel-endpoint.md`, `/nouvelle-page.md`, `/terminer-tache.md`) dans `.clinerules/workflows/`.
- Skills dans `.cline/skills/` : `ef-core-migration`, `isolation-utilisateur`, `tests-flowlens`.
