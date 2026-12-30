# FlowLens

FlowLens est une application web d'analyse de dépôts Git. L'utilisateur crée un projet, colle le lien de son dépôt (GitHub, GitLab, Bitbucket ou instance auto-hébergée) et obtient les **5 métriques DORA** ainsi que des KPI d'activité (commits, contributeurs, PR/MR, CI, tickets).

**En ligne** : <https://flowlens-og-abfheubddnhfdhgf.austriaeast-01.azurewebsites.net>. GitHub et GitLab fonctionnent ; Bitbucket et les instances auto-hébergées sont prévus.

> Projet de fin d'année (PFA), réalisé en binôme.

## Pile technique

| Couche | Technologies |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API, C#, EF Core + Npgsql, Identity + JWT, Hangfire, Serilog |
| Frontend | React + TypeScript + Vite, Tailwind CSS, shadcn/ui, TanStack Query, Recharts |
| Base de données | PostgreSQL 16 |
| CI/CD | GitHub Actions, image GHCR, déploiement sur Azure App Service : test, pré-production, puis production après accord |
| Hébergement en code | Terraform (dossier `infra/`) |
| DevSecOps | Dependabot, Gitleaks ; prévus : CodeQL, SonarQube Cloud, Trivy |

## Structure du dépôt

```text
backend/     solution .NET (Clean Architecture : Domain, Application, Infrastructure, Api, tests)
frontend/    application React (Vite)
docs/        cahier des charges, dossier technique, étapes de réalisation
infra/       hébergement Azure décrit avec Terraform
.github/     workflows CI/CD et sécurité
Dockerfile   image unique (site + API)
```

## Documentation

- [Cahier des charges](docs/01-cahier-des-charges.md)
- [Projet détaillé (dossier technique)](docs/02-projet-detaille.md)
- [Étapes de réalisation](docs/03-etapes-de-realisation.md) et [journal](docs/13-journal.md)
- [Guide de l'assistant IA local](docs/04-guide-llm-local.md)
- [Guide des indicateurs](docs/05-indicateurs.md)
- [Guide de mise en ligne](docs/06-deploiement.md)
- [Conception des métriques DORA](docs/07-conception-dora.md) et [plan de réalisation](docs/08-plan-dora.md)
- [Plan Terraform et trois environnements](docs/10-plan-terraform.md)
- [Carte de l'architecture](docs/11-carte-architecture/README.md)

## Trois environnements

```text
Fusion sur main → CI → une image → test → pré-production → accord humain → production
```

| Environnement | Adresse |
|---|---|
| Test | <https://flowlens-og-test.azurewebsites.net> |
| Pré-production | <https://flowlens-og-preprod.azurewebsites.net> |
| Production | <https://flowlens-og-abfheubddnhfdhgf.austriaeast-01.azurewebsites.net> |

La même image passe par les trois sites. Chaque site a sa propre base et ses propres secrets. Test et pré-production sont arrêtés quand ils ne servent pas : les démarrer avant une fusion.

## Démarrage local

Prérequis : .NET SDK 10, Node.js LTS, PostgreSQL 16+, `dotnet-ef`, [Mailpit](https://mailpit.axllent.org/) (e-mails de test).

```powershell
# 1. Secrets locaux (jamais dans Git) : base de données et clé de signature JWT
cd backend
powershell -ExecutionPolicy Bypass -File scripts/setup-dev-secrets.ps1 -DbPassword <mot de passe postgres>

# 2. Base de données (crée la base si besoin et applique les migrations)
dotnet ef database update --project src/FlowLens.Infrastructure --startup-project src/FlowLens.Api

# 3. API sur http://localhost:5062 (documentation sur /scalar)
dotnet run --project src/FlowLens.Api

# 4. E-mails : Mailpit écoute en SMTP sur localhost:1025, interface sur http://localhost:8025
mailpit

# 5. Frontend sur http://localhost:5173 (Vite redirige /api vers l'API)
cd ../frontend
npm install
npm run dev
```

Pour envoyer de vrais e-mails (démonstration), remplacer Mailpit par un relais SMTP via les user-secrets, par exemple Gmail avec un mot de passe d'application : `Smtp:Host` = `smtp.gmail.com`, `Smtp:Port` = `587`, `Smtp:Security` = `StartTls`, `Smtp:User`, `Smtp:Password`, `Smtp:From`.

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

Les messages ne doivent pas créditer d'assistant IA comme co-auteur (lignes `Co-Authored-By:` ou de session ajoutées par un assistant). Un hook local le vérifie ; à activer une fois par clone :

```powershell
git config core.hooksPath .githooks
```

Le job `CI / commit-messages` refait la même vérification sur GitHub.

## Licence

[MIT](LICENSE)
