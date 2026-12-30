# Contexte actuel (à réécrire à la fin de chaque tâche)

## Reprendre ici (29/12/2026)

**État** : FlowLens est en ligne : https://flowlens-og-abfheubddnhfdhgf.austriaeast-01.azurewebsites.net. Chaque fusion sur `main` le met à jour (CI, puis CD). 3.1 DORA, guide PDF et messages du site fusionnés (PR 30 et 31), version en ligne `f39a930`.

**À faire, dans l'ordre**
1. **Terraform et trois environnements : accepté, un seul plan B1 partagé.** Suivre `docs/10-plan-terraform.md` ; étapes 1 et 2 terminées, étape 3 appliquée, vérifications en cours (voir « Terraform : où en est-on » ci-dessous). Pas à pas pour l'utilisateur : `docs/12-guide-terraform.pdf`. L'utilisateur n'a jamais utilisé Terraform : expliquer simplement, demander avant chaque installation, lire chaque `terraform plan` avec lui.
2. Projets de la classe (demande de l'encadrant, environ 14 dépôts) : tâches et constats en 3.5 et dans le journal du 28/12. L'utilisateur récupère les liens.
3. Webhooks (3.2), CodeQL et Trivy (4.1), Bitbucket si le temps le permet, répétition, tags.

**Branches** : PR 35 (étape 1) et 36 (étape 2) fusionnées le 29/12, `main` = `9a371e2`. Étape 3 sur `feat/terraform-test-preprod`, qui contient aussi `docs/terraform-step-2-done` : une seule PR pour les deux, à ouvrir et fusionner par l'utilisateur. Un commit par idée terminée, une PR par étape. `main` est protégée : passer par une branche et une PR.

### Terraform : où en est-on

Étape 3 : cases restantes dans `docs/10-plan-terraform.md`. Montrer chaque `plan` et attendre l'accord avant `apply`.

**Étape 3 appliquée le 29/12**
- `https://flowlens-og-test.azurewebsites.net` et `https://flowlens-og-preprod.azurewebsites.net` créés, `Healthy`, même version que la production (`9a371e2`). Production non modifiée ; second `plan` : `No changes`. Adresse d'image correcte sur les trois sites.
- Trois bases Neon séparées, PostgreSQL 16, adresses directes (sans `-pooler`).
- Mémoire du plan B1 : environ 77 % avec la production seule, **jusqu'à 89 % après la création**, puis 83 % après 30 minutes sans visite (limite : 85 %).
- **Les deux sites et leurs bases ne s'endorment pas** (30 minutes sans aucune requête, toujours chargés, bases actives). Cause probable, non confirmée : Hangfire. À décider : arrêter ces sites hors usage (`az webapp stop`), ou régler la cause, qui touche aussi le quota Neon de production.
- Reste : inscription, e-mail et connexion sur les deux sites (utilisateur) ; décision sur l'arrêt hors usage ; PR à ouvrir et fusionner.
- Jetons GitHub de test et de pré-production : durée proposée par défaut, 30 jours (28/01/2027). À vérifier avec l'utilisateur.

**Étape 2 appliquée le 29/12**
- Groupe, plan B1 et site importés ; verrous `keep-site` et `keep-plan` ; second `plan` : `No changes`. Site `Healthy`, version `f39a930`, secrets identiques (`compare-secrets.ps1`).
- **Piège** : en modifiant le site, azurerm 5.16.0 a réécrit l'image en `DOCKER|/ghcr.io/…` (barre en trop), sans que `plan` le montre. Remise à la main. Cause probable, non confirmée : adresse de registre vide après l'import. Tant que ce n'est pas corrigé, **ne pas appliquer un `plan` qui modifie `flowlens-og`**, et vérifier `linuxFxVersion` après chaque `apply`. Piste à essayer sur le site de test : `DOCKER_REGISTRY_SERVER_URL` = `https://ghcr.io`.
- Connexion sur le site confirmée par l'utilisateur.
- **Guide avec captures, privé** : `docs/12-guide-terraform-local/`, ignoré par Git, ne jamais le publier. Le compléter à chaque étape : `node capture.mjs`, puis `node build.mjs` (images attendues dans `figures.mjs`). Étapes 1 à 3 illustrées, portail Azure compris (rogner le bandeau du haut, qui montre l'e-mail, et masquer l'identifiant d'abonnement).

**En place depuis le 29/12**
- Terraform 1.17.3, Azure CLI 2.94.1, connexion à Azure for Students. Si `terraform` ou `az` est introuvable : `$env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User')`.
- *State* : groupe `flowlens-tfstate-rg`, stockage `flowlenstfstate5270` (Austria East, privé, versions conservées), conteneur `tfstate`. Rôle `Storage Blob Data Contributor` donné à l'utilisateur ; le coéquipier ne l'a pas.
- `infra/versions.tf` et `.terraform.lock.hcl` : `terraform init` réussi, verrou du *state* vérifié.

**À savoir**
- `flowlens-rg` est en `spaincentral` : écrire `location = "spaincentral"` dans `azurerm_resource_group`, sinon Terraform voudrait recréer le groupe. Plan B1 : `ASP-flowlensrg-964c`.
- Régions autorisées : Germany West Central, Austria East, Spain Central, Belgium Central, Denmark East.
- Tout le code du guide passe `terraform validate` avec azurerm 5.16.0. Seul `plan` dira s'il correspond au vrai site.
- Dépôt public : aucun identifiant d'abonnement, e-mail, chaîne de connexion ou clé dans les fichiers suivis.

**Si `az` reste bloqué** (constaté le 29/12) : sur ce PC, les serveurs Microsoft ne répondent pas en IPv6, alors qu'ils répondent en IPv4. Azure CLI essaie IPv6 d'abord et le code de connexion expire (`AADSTS70008`). Contournement temporaire, à refaire après un redémarrage, dans un PowerShell administrateur : `netsh interface ipv6 set prefixpolicy ::ffff:0:0/96 46 4 store=active`. Annuler : même commande avec `35`. Test : `curl.exe -6 -m 8 https://management.azure.com`. La fenêtre de compte Windows est désactivée (`core.enable_broker_on_windows=false`) : la connexion passe par le navigateur.

**Neon, à décider avec l'utilisateur** : 40,06 CU-heures du 23 au 29/12, environ 6 par jour, soit une base éveillée en permanence. À ce rythme, les 100 CU-heures gratuites de janvier seraient épuisées vers le 17, et la base de production suspendue. Cause probable, non vérifiée : Hangfire interroge la base en continu.

**Crédit Azure (29/12)** : 97 $ sur 100, expire le 22/12/2027 ; 2,85 $ dépensés en décembre.

### Autres points

**À confirmer par l'utilisateur** : « Resynchroniser » fait une fois par projet en ligne, puis cartes DORA vérifiées ; nouvelle date de démonstration (celle notée, le 26/12, est passée).

**Hébergement** : site `flowlens-og` (App Service B1, Austria East, groupe `flowlens-rg`) ; base Neon (Francfort), car Azure PostgreSQL B1ms n'a pas pu être créé ; e-mails Brevo ; image GHCR publique. Les secrets sont dans Azure et GitHub, jamais dans le dépôt. Guide : `docs/06-deploiement.md`.

**À surveiller**
- « GitHub ne répond pas » vu une fois, réussi au second essai ; cause non confirmée (piste dans le journal du 23/12).
- Les e-mails arrivent dans les indésirables (expéditeur Gmail) : confirmer le compte de démonstration à l'avance.
- Temps de calcul gratuit de Neon et crédit Azure.

**Base locale** : appliquer les migrations `AddDataProtectionKeys` et `AddCommitParents` si ce n'est pas fait (`dotnet ef database update`, voir le README).

**PR Dependabot** : ne pas fusionner 24 et 25 (images .NET 11, alors que l'application est en .NET 10), 20 (Identity 11) ni 27 (FluentAssertions 8, licence payante pour un usage commercial). Laisser 18, 19 et 26 pour après la démonstration.

## Méthode de travail

- Une étape = une branche, puis une explication complète et simple. L'utilisateur apprend et sera interrogé à l'oral : donner aussi les questions probables et leurs réponses.
- Montrer chaque commande de commit et de fusion, et attendre son accord. Il ouvre et fusionne lui-même les PR.
- Demander avant d'ajouter un paquet NuGet ou npm, ou d'installer un logiciel. Ne pas utiliser Docker Compose (consigne de l'encadrant).
- Après chaque étape, ajouter une entrée au « Journal des sessions » de `docs/03-etapes-de-realisation.md` sans rien y effacer.

## Repères techniques

- Commits : liste complète relue à chaque synchronisation ; `IsMerge` = commit compté, lignes à 0.
- 2.5 : `Application/Metrics` (contrats `ActivityMetricsResponse`, `TimeseriesResponse`, `IMetricsService`, `MetricsErrors.InvalidPeriod`, formules pures `ActivityFormulas` : médiane, bus factor, part du plus actif, taille S/M/L/XL, semaine = lundi UTC). `Infrastructure/Metrics/MetricsService` : projet et dépôt trouvés via les filtres par utilisateur, puis lecture des tables d'activité par `RepositoryId` seulement ; calcul en mémoire.
- Règles de calcul : dates UTC ; période [from, to[ (to absent = maintenant, from absent = tout) ; médianes arrondies à 1 décimale, null sans données ; auteur = login, sinon nom du commit ; PR fusionnées comptées sur `MergedAt` ; « ouvertes en ce moment » et branches/bugs ouverts sans filtre de période ; branche inactive = pas de commit depuis 30 j ; CI : succès / (succès + échecs).
- API : `GET /api/v1/projects/{id}/metrics/activity?from&to` et `/metrics/timeseries?from&to` (un point par semaine, semaines vides comprises) ; 400 `invalid-period`, 404 projet d'un autre.
- 3.1 DORA : `DoraMetricsService` (source, cache par dépôt + `LastSyncedAt` + période arrondie à 5 min), `CommitHistory` (`Commit.ParentShas`), `DoraFormulas`, `DoraLevels` (section `Dora`) ; `GET /metrics/dora`. Conception : `docs/07-conception-dora.md`.
- Frontend : `ProjectDashboard` (chargé à la demande sous `ProjectPage` quand `lastSyncAt` existe) porte la période de `ProjectDora` et `ProjectActivity`, `PeriodPicker` (7/30/90 j, tout, personnalisée), `KpiCard`, `ActivityCharts` (Recharts + carte jour × heure en CSS), `metricsApi` (`periodQuery`, `formatHours`).
- Cline (LLM local) : chaque commande lancée par Cline repart de la racine du dépôt (le `cd` est perdu) et `&&` n'existe pas dans PowerShell 5.1 → lui donner des commandes en une ligne avec chemins complets (`dotnet build D:\PFA_5th\flowlens\backend\FlowLens.sln`).
- Astuce : si l'API tourne pendant un build, utiliser `--artifacts-path` (ou `UseArtifactsOutput`/`ArtifactsPath` pour `dotnet ef` et `dotnet run`).
