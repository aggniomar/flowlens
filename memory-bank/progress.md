# Avancement (une ligne par case terminée, la plus récente en haut)

- 27/12 — Carte de l'architecture (OpenFlowKit) : `docs/11-carte-architecture/`, 4 vues en SVG et fichiers modifiables.
- 23/12 — 3.1 Métriques DORA : parents des commits, `CommitHistory`, `DoraFormulas`, `DoraMetricsService`, `GET /projects/{id}/metrics/dora`, 5 cartes sur la page du projet, 2 valeurs dans « Mes projets ». 198 tests unitaires, 97 tests d'intégration, 61 tests frontend.
- 23/12 — FlowLens en ligne : App Service (Austria East), base Neon, e-mails Brevo, CD vert de bout en bout, notre dépôt analysé en ligne.
- 22/12 — PR 23 fusionnée ; premier CD réussi, image publique sur GHCR (déploiement Azure en attente des services).
- 22/12 — Azure remplace Render et Neon : `cd.yml` (image GHCR, App Service), guide réécrit.
- 22/12 — Préparation de la mise en ligne : image Docker unique, clés chiffrées en base, e-mails Brevo, guide `docs/06-deploiement.md`. 122 tests unitaires, 76 tests d'intégration.
- 22/12 — Corrections : commits manquants, lignes comptées deux fois, carte « Pull requests », branches inactives GitHub, fuseau de la carte jour × heure, inscriptions simultanées ; guide `docs/05-indicateurs.md`. 118 tests unitaires, 76 tests d'intégration, 43 tests frontend.
- 16/12 — 2.5 KPI d'activité : formules (`ActivityFormulas`), `MetricsService`, `GET /projects/{id}/metrics/activity` et `/metrics/timeseries`, tableau de bord Activité (période, cartes, graphiques Recharts, carte jour × heure). 118 tests unitaires, 68 tests d'intégration, 43 tests frontend.
- 15/12 — 2.4 Analyse : Hangfire, SyncOrchestrator (curseurs, UPSERT idempotent, quotas, erreurs), collecte GitHub et GitLab, endpoints de synchronisation, écran « Analyse en cours ». 92 tests unitaires, 59 tests d'intégration, 26 tests frontend.
- 15/12 — 2.3 Jetons et ajout du dépôt (avec Polly) : jetons chiffrés, dépôts, synchronisations, tables d'activité, adaptateurs GitHub/GitLab, ajout du dépôt (202), assistant étape 3 complet. 92 tests unitaires, 49 tests d'intégration, 21 tests frontend.
- 15/12 — 2.2 Détection du lien : normalisation, fournisseur, visibilité sans jeton, anti-SSRF, endpoint detect, assistant étapes 2 et 3 (envoi du jeton avec 2.3). 82 tests unitaires, 36 tests d'intégration, 19 tests frontend.
- 15/12 — 2.1 Projets terminée : entité + migration AddProjects, filtre par utilisateur, CRUD /api/v1/projects, pages « Mes projets » et « Nouveau projet ». 24 tests unitaires, 25 tests d'intégration, 16 tests frontend.
- 15/12 — Configuration de Cline (règles, workflows, skills, memory bank).
- 15/12 — Phase 1 (1.1 à 1.4) terminée : Identity, e-mail MailKit/Mailpit, endpoints auth + /me, pages d'authentification. 32 tests backend, 10 tests frontend.
- 14/12 — Phase 0 : dépôt, squelettes backend/frontend, CI, Gitleaks, Dependabot, garde-fou des messages de commit (PR #6).
