# Technique

- Backend : .NET 10, ASP.NET Core (contrôleurs), EF Core 10 + Npgsql (PostgreSQL local, service `postgresql-x64-19`), Identity (sans rôles) + JWT 15 min + refresh token 7 j en cookie HttpOnly, FluentValidation 12, MailKit, Serilog, Scalar.
- Frontend : React 19, TypeScript strict, Vite 8, React Router 8 (`react-router`), TanStack Query 5, React Hook Form + Zod 4, Tailwind 4 + composants shadcn (`src/components/ui`), Vitest.
- Lancer en local (3 terminaux) : `mailpit` (interface http://localhost:8025) ; `cd backend; dotnet run --project src/FlowLens.Api` (http://localhost:5062, docs /scalar) ; `cd frontend; npm.cmd run dev` (http://localhost:5173, `/api` redirigé vers l'API).
- Secrets locaux : `dotnet user-secrets` (`ConnectionStrings:Default`, `Jwt:SigningKey`), posés par `backend/scripts/setup-dev-secrets.ps1`. Jamais dans Git.
- Build stricte : avertissements = erreurs, analyseurs `latest-recommended`, `dotnet format` vérifié en CI.
- CI GitHub : jobs `backend`, `frontend`, `commit-messages`, `gitleaks` obligatoires sur `main` (PR obligatoire, pas de push forcé).

- Image Docker unique (`Dockerfile` à la racine) : l'API sert le site React, port 10000, utilisateur non-root. Migrations au démarrage (`Database__MigrateOnStart`), en-têtes du proxy (`ReverseProxy__Enabled`).
- En production : clés Data Protection en base, chiffrées avec `DataProtection__Secret` ; e-mails par l'API Brevo si `Brevo__ApiKey` est défini, sinon SMTP.
- CD (`cd.yml`) : après un CI vert sur `main`, construit et essaie l'image, la publie sur GHCR, la déploie sur Azure App Service et vérifie `/version.txt`. Démarrage manuel possible.
