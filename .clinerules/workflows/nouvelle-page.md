# /nouvelle-page.md : ajouter une page React

Entrée : le nom de la page, la route, les données affichées et l'endpoint utilisé.

1. Types : ajoute les DTO manquants dans `frontend/src/api/types.ts` (mêmes noms de champs que le JSON de l'API, en camelCase).
2. API : `frontend/src/features/<feature>/<feature>Api.ts` avec `apiFetch` (copie `features/profile/profileApi.ts`).
3. Schéma Zod si formulaire : `features/<feature>/schemas.ts`, mêmes règles que le validateur backend.
4. Page : `features/<feature>/<Nom>Page.tsx`. Données avec `useQuery` ; états **chargement**, **erreur** (`Alert variant="error"`) et **vide** obligatoires. Formulaire avec `useForm` + `zodResolver` + `FormField` + `applyServerErrors`.
5. Route : ajoute-la dans `frontend/src/routes.tsx`, **dans** le bloc `RequireAuth` si la page demande une connexion.
6. Test : `<Nom>Page.test.tsx` (rendu, état vide, une action principale avec `fetch` simulé).
7. Depuis `frontend/` : `npm.cmd run format`, `npm.cmd run lint`, `npm.cmd run test`, `npm.cmd run build`. Puis `/terminer-tache.md`.
