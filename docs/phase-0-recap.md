# Phase 0 recap: what was done, how, and the commands

All commands are PowerShell, run from `D:\PFA_5th\flowlens` unless a `cd` says otherwise.

## 1. Repository and documents

What: the planning documents went into `docs/`, the Cline rules into `.clinerules/flowlens.md`, and the basic repository files were added.

```powershell
git init -b main
mkdir docs, .clinerules
# copied 01..04 *.md into docs/ and clinerules-flowlens.md to .clinerules/flowlens.md
dotnet new gitignore            # Visual Studio / .NET .gitignore, then Node + secrets rules appended by hand
```

Files written by hand: `README.md` (stack, structure, Conventional Commits), `LICENSE` (MIT), `.editorconfig` (LF endings, C# style, 4 spaces for C#), `.gitattributes` (forces LF in Git so the Linux CI and Windows agree), `.github/pull_request_template.md`.

## 2. Backend skeleton (.NET 10, Clean Architecture)

```powershell
mkdir backend; cd backend
dotnet new sln -n FlowLens --format sln
dotnet new classlib -n FlowLens.Domain         -o src/FlowLens.Domain
dotnet new classlib -n FlowLens.Application    -o src/FlowLens.Application
dotnet new classlib -n FlowLens.Infrastructure -o src/FlowLens.Infrastructure
dotnet new webapi   -n FlowLens.Api            -o src/FlowLens.Api --use-controllers
dotnet new xunit    -n FlowLens.UnitTests        -o tests/FlowLens.UnitTests
dotnet new xunit    -n FlowLens.IntegrationTests -o tests/FlowLens.IntegrationTests
Get-ChildItem -Recurse -Filter *.csproj | ForEach-Object { dotnet sln add $_.FullName }

# Dependencies point inwards: Api -> Infrastructure -> Application -> Domain
dotnet add src/FlowLens.Application    reference src/FlowLens.Domain
dotnet add src/FlowLens.Infrastructure reference src/FlowLens.Application
dotnet add src/FlowLens.Api            reference src/FlowLens.Application src/FlowLens.Infrastructure
dotnet add tests/FlowLens.UnitTests    reference src/FlowLens.Domain src/FlowLens.Application
dotnet add tests/FlowLens.IntegrationTests reference src/FlowLens.Api
```

API configuration (`src/FlowLens.Api/Program.cs`): Serilog logging, OpenAPI document + Scalar UI at `/scalar` (development only), Problem Details for errors, `/health` (includes a database check), CORS for `http://localhost:5173`.

```powershell
dotnet add src/FlowLens.Api package Scalar.AspNetCore
dotnet add src/FlowLens.Api package Serilog.AspNetCore
dotnet add src/FlowLens.Api package System.Text.Json     # pins 11.0.1, fixes a known vulnerability pulled in by Serilog
```

Strict build: `backend/Directory.Build.props` turns on nullable, `TreatWarningsAsErrors` and the recommended .NET analyzers for every project.

First test: `tests/FlowLens.UnitTests/SmokeTests.cs` with xUnit + FluentAssertions 7.2.0 (version 8 requires a paid license).

```powershell
dotnet add tests/FlowLens.UnitTests package FluentAssertions --version 7.2.0
```

Database (EF Core 10 + PostgreSQL): `AppDbContext` in `Infrastructure/Persistence`, registered by `AddInfrastructure()`; connection string read from `ConnectionStrings:Default`.

```powershell
dotnet tool install -g dotnet-ef --version 10.*
dotnet add src/FlowLens.Infrastructure package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.0.4
dotnet add src/FlowLens.Api package Microsoft.EntityFrameworkCore.Design --version 10.0.16
dotnet add src/FlowLens.Api package Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore --version 10.0.16
dotnet user-secrets init --project src/FlowLens.Api
dotnet ef migrations add InitialCreate --project src/FlowLens.Infrastructure --startup-project src/FlowLens.Api --output-dir Persistence/Migrations
```

**To do once on your PC** (the password stays on your machine, never in Git):

```powershell
cd backend
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=flowlens;Username=postgres;Password=YOUR_POSTGRES_PASSWORD" --project src/FlowLens.Api
dotnet ef database update --project src/FlowLens.Infrastructure --startup-project src/FlowLens.Api
dotnet run --project src/FlowLens.Api      # then open http://localhost:5062/health and http://localhost:5062/scalar
```

Checks used every time:

```powershell
dotnet build
dotnet test
dotnet format --verify-no-changes
```

## 3. Frontend skeleton (React + TypeScript + Vite)

```powershell
npm create vite@latest frontend -- --template react-ts --no-interactive
cd frontend
npm install
npm install react-router @tanstack/react-query react-hook-form zod @hookform/resolvers recharts
npm install -D tailwindcss @tailwindcss/vite
npx shadcn@latest init --defaults --yes
npm install -D prettier vitest jsdom @testing-library/react @testing-library/jest-dom @testing-library/user-event
```

Written by hand: `vite.config.ts` (Tailwind plugin, `@` alias to `src`, port 5173), `src/routes.tsx` (routes `/`, `/register`, `/login`, `/check-email`, `/confirm-email`, `/repositories`, `/repositories/:id`), `src/components/layout/AppLayout.tsx` (navigation bar + content), `src/pages/PlaceholderPage.tsx` and its test, `src/api/client.ts` (base URL from `VITE_API_URL`, errors as Problem Details), `.env.example`, `vitest.config.ts`, `.prettierrc.json`, `.oxlintrc.json`.

Linter: oxlint (comes with the Vite template) instead of ESLint, because `typescript-eslint` does not support TypeScript 7 yet.

Checks used every time:

```powershell
npm run lint
npm run format:check
npm run test
npm run build
npm run dev        # http://localhost:5173
```

## 4. CI and basic security

- `.github/workflows/ci.yml`: a backend job (restore, build in Release, `dotnet format` check, tests with coverage, PostgreSQL 16 service) and a frontend job (`npm ci`, lint, Prettier check, tests, build).
- `.github/workflows/security.yml`: Gitleaks secret scan on every push, PR and every Monday.
- `.github/dependabot.yml`: weekly updates for NuGet, npm and GitHub Actions (Docker is commented out until the Dockerfiles exist in Phase 4).

## 5. Commits and push

```powershell
git config user.name  "aggniomar"
git config user.email "365088806+aggniomar@users.noreply.github.com"

git add docs .clinerules
git commit -m "docs: add project documents and Cline rules"
git add README.md LICENSE .gitignore .gitattributes .editorconfig .github/pull_request_template.md
git commit -m "chore: add README, license, gitignore, editorconfig and PR template"
git add backend
git commit -m "feat(backend): scaffold Clean Architecture solution with API, EF Core and tests"
git add frontend
git commit -m "feat(frontend): scaffold React app with Vite, Tailwind, shadcn/ui and routes"
git add .github
git commit -m "ci: add CI workflow, Gitleaks security workflow and Dependabot"

git remote add origin https://github.com/aggniomar/flowlens.git
git push -u origin main
```

Removing the co-author lines from the 5 commits, then replacing them on GitHub (run in Git Bash):

```bash
git branch backup-before-rewrite
git filter-branch -f --msg-filter "sed -e '/^Co-Authored-By:/d' | git stripspace" -- main
git push --force-with-lease origin main
```

Later:

```powershell
git add docs/03-etapes-de-realisation.md
git commit -m "docs: update Phase 0 progress in the checklist"
git push
```

## 6. Local AI assistant

```powershell
code --install-extension saoudrizwan.claude-dev     # Cline
ollama pull qwen3-coder:30b
# Modelfile: FROM qwen3-coder:30b / PARAMETER num_ctx 32768
ollama create qwen3-coder-32k -f Modelfile
```

The model is downloaded but does not load yet: the C: drive is full (0.2 GB free), so Windows cannot grow the page file and the 4 GB memory allocation fails.
