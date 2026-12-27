# FlowLens : site web

React 19, TypeScript, Vite, Tailwind CSS, TanStack Query. Le démarrage complet (base, API, e-mails) est dans le [README principal](../README.md#démarrage-local).

| Commande         | Rôle                                                                        |
| ---------------- | --------------------------------------------------------------------------- |
| `npm install`    | Installer les dépendances                                                   |
| `npm run dev`    | Lancer le site sur <http://localhost:5173> (`/api` est redirigé vers l'API) |
| `npm test`       | Lancer les tests (Vitest)                                                   |
| `npm run lint`   | Vérifier le code (oxlint)                                                   |
| `npm run format` | Mettre en forme (Prettier) ; `format:check` vérifie seulement               |
| `npm run build`  | Vérifier les types et construire `dist/`                                    |

```text
src/api/         appels à l'API et types
src/components/  composants communs (shadcn/ui, mise en page)
src/features/    une fonctionnalité par dossier : auth, projects…
src/routes.tsx   adresses du site
```
