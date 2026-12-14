# FlowLens

FlowLens est une application web d'analyse de dépôts Git. L'utilisateur crée un projet, colle le lien de son dépôt (GitHub, GitLab, Bitbucket ou instance auto-hébergée) et obtient les **5 métriques DORA** ainsi que des KPI d'activité (commits, contributeurs, PR/MR, CI, tickets).

> Projet de fin d'année (PFA), réalisé en binôme.

## Pile technique

| Couche | Technologies |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API, C#, EF Core + Npgsql, Identity + JWT, Hangfire, Serilog |
| Frontend | React + TypeScript + Vite, Tailwind CSS, shadcn/ui, TanStack Query, Recharts |
| Base de données | PostgreSQL 16 |
| CI/CD | GitHub Actions, images GHCR, déploiement SSH |
| DevSecOps | Dependabot, Gitleaks, CodeQL, SonarQube Cloud, Trivy |

## Structure du dépôt

```text
backend/     solution .NET (Clean Architecture : Domain, Application, Infrastructure, Api, tests)
frontend/    application React (Vite)
docs/        cahier des charges, dossier technique, étapes de réalisation
.clinerules/ règles pour l'assistant IA local (Cline)
.github/     workflows CI/CD et sécurité
```

## Documentation

- [Cahier des charges](docs/01-cahier-des-charges.md)
- [Projet détaillé (dossier technique)](docs/02-projet-detaille.md)
- [Étapes de réalisation (suivi d'avancement)](docs/03-etapes-de-realisation.md)
- [Guide de l'assistant IA local](docs/04-guide-llm-local.md)

## Démarrage local

*Les instructions d'installation seront complétées au fil de la Phase 0 (squelettes backend et frontend).*

## Convention de commits

Les messages de commit suivent [Conventional Commits](https://www.conventionalcommits.org/fr/) et sont rédigés en anglais :

```text
<type>(<portée optionnelle>): <description>

feat(auth): add email confirmation endpoint
fix(sync): handle GitLab pagination on subgroups
ci: add gitleaks job
docs: update README
test: cover repository link detector
```

Types utilisés : `feat`, `fix`, `docs`, `test`, `refactor`, `ci`, `build`, `chore`, `perf`, `style`.

Les messages ne doivent pas créditer d'assistant IA comme co-auteur (`Co-Authored-By: Claude…`, `Claude-Session:`). Un hook local le vérifie ; à activer une fois par clone :

```powershell
git config core.hooksPath .githooks
```

Le job `CI / commit-messages` refait la même vérification sur GitHub.

## Licence

[MIT](LICENSE)
