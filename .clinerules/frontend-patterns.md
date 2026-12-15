---
paths:
  - "frontend/**"
---

# Frontend : comment le code est écrit (copie ces modèles)

React 19 + TypeScript strict + Vite, React Router (`react-router`), React Hook Form + Zod, Tailwind + composants `src/components/ui`. Textes de l'interface **en français**.

## Où mettre quoi
| Quoi | Dossier | Modèle à copier |
|---|---|---|
| Types des DTO de l'API | `src/api/types.ts` | `UserResponse`, `CompanyDto` |
| Appels API d'une fonctionnalité | `src/features/<feature>/<feature>Api.ts` | `features/profile/profileApi.ts` |
| Schémas Zod (mêmes règles que le backend) | `src/features/<feature>/schemas.ts` | `features/auth/schemas.ts` |
| Pages | `src/features/<feature>/<Nom>Page.tsx` | `features/profile/ProfilePage.tsx`, `features/projects/ProjectsPage.tsx` |
| Routes | `src/routes.tsx` (pages connectées **dans** le bloc `RequireAuth`) | |
| Tests | à côté du fichier : `<Nom>.test.tsx` | `features/auth/RegisterPage.test.tsx` |

## Règles
- Appels HTTP : **toujours** `apiFetch<T>('/chemin', { method, body: JSON.stringify(...) })` de `@/api/client` (il ajoute le jeton et gère le 401 → refresh). Jamais `fetch` direct, jamais d'URL complète, jamais de jeton dans `localStorage`.
- Lecture de données : TanStack Query (`useQuery({ queryKey: ['projects'], queryFn: projectsApi.list })`), et `useMutation` + `queryClient.invalidateQueries` après une écriture.
- Formulaires : `useForm({ resolver: zodResolver(schema), defaultValues })`, champs avec `FormField` + `Input`, erreurs serveur avec `applyServerErrors(error, setError)`, `noValidate` sur `<form>`.
- Erreurs API : `error instanceof ApiError`, `error.status`, `error.code` (fin du `type` Problem Details, ex. `project-name-taken`).
- UI : `Button`, `buttonVariants` (pour un `Link` stylé), `Input`, `NativeSelect`, `Label`, `Alert`. Icônes `lucide-react`. Pas de nouvelle bibliothèque UI.
- Imports avec l'alias `@/`. Composants en fonctions nommées exportées (`export function XPage()`).
- Style Prettier : pas de point-virgule, guillemets simples, 100 colonnes. Lance `npm.cmd run format` avant de terminer.

## Tests (Vitest + Testing Library)
- Envelopper dans `<MemoryRouter>` ; pour TanStack Query, créer un `new QueryClient()` par test et envelopper dans `<QueryClientProvider>`.
- Simuler l'API avec `vi.spyOn(globalThis, 'fetch').mockResolvedValue(new Response(JSON.stringify(...), { status: 200 }))` et `afterEach(() => vi.restoreAllMocks())`.
- Chercher par rôle ou libellé : `screen.getByRole('button', { name: 'Nouveau projet' })`, `screen.getByLabelText('Nom')`.
