# Contexte actuel (à réécrire à la fin de chaque tâche)

- Date : 15/12/2026.
- Branches : `feat/2-1-projets` (2.1, PR à fusionner) puis `feat/2-2-detection` (2.2, construite au-dessus de 2.1).
- 2.2 faite : `RepositoryLinkParser` (Application, sans réseau) normalise le lien ; `RepositoryLinkDetector` (Infrastructure) reconnaît github.com / gitlab.com / bitbucket.org, sonde les autres hôtes (GitLab auto-hébergé via `/api/v4/version`, GitHub Enterprise via `/api/v3/meta`, résultat en cache 1 h), puis appelle l'API sans jeton : 200 → public, 401/403/404 → jeton requis. Client HTTP nommé `repository-probe` protégé par `SsrfGuard` (IP privées/locales refusées à la connexion, pas de redirection, délai `Detection:ProbeTimeoutSeconds` = 5 s). Endpoint `POST /api/v1/projects/{id}/repository/detect` (ne sauvegarde rien). Frontend : `/projects/{id}/repository` = étapes 2 et 3 de l'assistant (détection en direct, guide de jeton par fournisseur).
- Nouveaux `ErrorKind` : `Unprocessable` (422) et `Unavailable` (503).
- Tests : `FakeProviderApi` remplace GitHub/GitLab/Bitbucket dans les tests d'intégration (aucun appel internet).
- **Prochaine case** : 2.3 « Entité `ProviderCredential` + `ITokenProtector` ». L'étape 3 de l'assistant attend 2.3 pour envoyer le jeton et proposer un jeton déjà enregistré.
- Limite connue : sans jeton, l'API GitHub accepte 60 requêtes/heure par adresse IP (le jeton technique de la plateforme, en 2.3, lève cette limite).
