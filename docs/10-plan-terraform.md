# FlowLens — Plan : Terraform et trois environnements

> Statut : **accepté** le 28/12/2026, avec un seul plan B1 partagé. Reprendre à la première case non cochée. Étapes 1 à 3 faites, PR 35, 36 et 37 fusionnées ; reste à l'étape 3 l'essai d'inscription par l'utilisateur. Prochaine : étape 4.
> Une case cochée = étape faite et vérifiée.
> Pas à pas complet, avec le code : [`12-guide-terraform.pdf`](12-guide-terraform.pdf) (en anglais).

**But** : décrire l'hébergement Azure en code et faire passer chaque version par test, puis pré-production, puis production.

**Demande** : l'encadrant (Terraform et trois environnements). Ce plan remplace la décision « pas de `staging` : un seul site Azure ».

**Principe** : Terraform crée les sites. GitHub Actions y dépose l'application. Une seule image est construite par version : celle qui a été essayée est celle qui part en production.

```text
Fusion sur main → CI → une image → test → pré-production → accord humain → production
                                  (auto)      (auto)          (clic)
```

## 1. Choix retenus

| Sujet | Choix | Raison |
|---|---|---|
| Azure | Un seul plan B1 pour les trois sites | Pas de coût en plus. Limite : ils partagent 1 cœur et 1,75 Go de mémoire |
| Bases | Trois projets Neon séparés, créés à la main | Données isolées, et un quota gratuit par projet |
| Terraform | Gère Azure seulement | Neon, Brevo et GitHub demandent peu de réglages ; moins de jetons à protéger |
| Lancement | `plan` et `apply` depuis le PC de l'utilisateur | Pas de compte Azure de service à créer ; chaque changement est lu avant d'être appliqué |
| Mémoire de Terraform (*state*) | Stockage Azure privé | Elle contient des secrets en clair : jamais dans Git |
| Site actuel | Importé, pas recréé | Même adresse, mêmes données |

| Environnement | Site Azure | Environnement GitHub | Accord | Always On |
|---|---|---|---|---|
| Test | `flowlens-og-test` | `test` | Non | Non |
| Pré-production | `flowlens-og-preprod` | `preprod` | Non | Non |
| Production | `flowlens-og` (existant) | `production` (existant) | **Oui** | Oui |

Ne pas nommer un environnement `prod-…` : `DoraFormulas.IsProduction` le compterait comme une production. `test` et `preprod` sont bien ignorés.

## 2. Coûts

| Élément | Un plan partagé (**retenu**) | Trois plans séparés |
|---|---|---|
| App Service B1 (13,87 $ affichés à la création) | 13,87 $ / mois | 41,61 $ / mois |
| Stockage du *state* | Quelques centimes (estimation) | Quelques centimes (estimation) |
| Terraform, GitHub Actions et accord (dépôt public) | 0 $ | 0 $ |
| Neon, offre gratuite | 0 $ | 0 $ |
| **Durée d'un crédit de 100 $** | **environ 7 mois** | **environ 2 mois** |

Vérifier le prix et le crédit restant dans Azure avant l'étape 3.

**Point à surveiller, déjà vrai aujourd'hui** : Neon offre 100 CU-heures par mois et par projet, soit environ 400 heures à la taille minimale (0,25 CU). Un mois en compte environ 730. Si nos tâches de fond gardent la base de production éveillée, elle peut être **suspendue avant la fin du mois**. Dans ce cas, l'offre payante coûterait environ 19 $ par mois (182 CU-heures × 0,106 $), hors stockage. Regarder **Usage** dans Neon avant de décider.

En test et en pré-production, sans Always On, le site devait s'endormir quand personne ne l'utilise, et sa base aussi. **Mesuré le 30/12 : ce n'est pas le cas** après 30 minutes sans visite. Cause probable, non confirmée : Hangfire interroge la base en continu.

## 3. Règles valables partout

- Lire tout le `terraform plan` avant chaque `apply`. S'il annonce `destroy` ou `must be replaced` sur `flowlens-og`, le plan B1 ou `flowlens-rg` : **arrêter**.
- Ne jamais changer le `DataProtection__Secret` de production : les jetons enregistrés deviendraient illisibles.
- Aucun secret dans Git, un message ou une capture. Chaque environnement a ses propres secrets et sa propre base.
- Versions : Terraform 1.17, fournisseur `hashicorp/azurerm` 5.x, `hashicorp/random` 3.x ; `.terraform.lock.hcl` est dans Git.
- Pas de Docker Compose. Demander avant d'installer un logiciel. Montrer chaque commande Git et attendre l'accord.

## 4. Fichiers

| Fichier | Rôle |
|---|---|
| `infra/versions.tf` | versions et adresse du *state* |
| `infra/main.tf` | groupe, plan B1, trois appels du module `site` |
| `infra/imports.tf` | rattache le groupe, le plan et le site existants |
| `infra/variables.tf`, `outputs.tf` | valeurs demandées ; adresses des sites |
| `infra/secrets.auto.tfvars` | valeurs secrètes, **ignoré par Git** |
| `infra/modules/site/` | le moule commun d'un site |
| `.github/workflows/deploy.yml` | dépose une image dans un environnement et vérifie la version |
| `.github/workflows/cd.yml` (modifié) | construit l'image, puis appelle `deploy.yml` trois fois |
| `.github/workflows/ci.yml` (modifié) | contrôle les fichiers Terraform |

---

## Étape 1 — Préparer (aucun effet sur le site)

- [x] Terminer le commit et la PR des documents en cours, puis créer `feat/terraform-environments` depuis `main` à jour.
- [x] Avec accord, installer Terraform et Azure CLI. Vérifier : `terraform version`, `az version`. *(1.17.3 et 2.94.1)*
- [x] L'utilisateur se connecte avec `az login`. Vérifier : `az account show` affiche l'abonnement étudiant.
- [x] Noter la consommation Neon et le crédit Azure restant. *(29/12 — Neon : 40,06 CU-heures ; Azure : 97 $ sur 100, expire le 22/12/2027, 2,85 $ dépensés en décembre.)*
- [x] Ajouter à `.gitignore` : `.terraform/`, `*.tfstate*`, `*.tfvars`, `*.tfplan`. Vérifier avec `git check-ignore infra/secrets.auto.tfvars`.
- [x] Créer un stockage Azure privé avec un conteneur `tfstate`, le *versioning* activé et le rôle `Storage Blob Data Contributor` pour l'utilisateur. Si Austria East le refuse, prendre une autre région autorisée.

**Terminé quand** : `terraform init` réussit avec ce stockage.

## Étape 2 — Faire entrer le site actuel dans Terraform

**Module `site`** — entrées : `name`, `resource_group_name`, `location`, `service_plan_id`, `frontend_url`, `always_on` (bool), `health_check_path` (string ou `null`), `secrets` (map, `sensitive`). Sorties : `name`, `url`.

- [x] Poser à la main, dans Azure, un verrou **Delete** sur `flowlens-og` et sur le plan B1. Terraform ne le gère pas : même un `apply` erroné ne peut pas les supprimer.
- [x] Écrire le module avec les réglages de [`06-deploiement.md`](06-deploiement.md) (sections 8 et 9) : port `10000`, HTTPS seul, publication SCM active, `BackgroundJobs__WorkerCount` à `2`. *(Ajouté : `WEBSITES_ENABLE_APP_SERVICE_STORAGE` à `false`, présent dans Azure.)*
- [x] Dans le module, ignorer `site_config[0].application_stack` (`lifecycle.ignore_changes`) : l'image appartient au CD. Sans cela, Terraform remettrait une ancienne version.
- [x] Copier les valeurs actuelles de production dans `secrets.auto.tfvars`, à l'identique (par l'utilisateur).
- [x] Écrire les blocs `import` pour `flowlens-rg`, le plan B1 et `flowlens-og`, avec leurs vrais identifiants Azure.
- [x] Lancer `terraform plan` et corriger le code jusqu'à obtenir **3 to import, 0 to add, 0 to change, 0 to destroy**. Tout écart restant est expliqué et accepté avant `apply`. *(Obtenu : 3 to import, 0 to add, 1 to change, 0 to destroy. Accepté : deux valeurs par défaut `Allow` écrites en clair, aucun réglage modifié.)*
- [x] `terraform apply`, puis vérifier `/health`, `/version.txt` et une connexion sur le site. *(Connexion confirmée par l'utilisateur.)*
- [ ] **Avant tout nouvel `apply` qui modifie `flowlens-og`** : corriger l'adresse de l'image. Le premier `apply` l'a réécrite en `DOCKER|/ghcr.io/…` (barre en trop) ; elle a été remise à la main. `plan` ne le montre pas, car l'image est ignorée. Piste à essayer d'abord sur le site de test : `DOCKER_REGISTRY_SERVER_URL` = `https://ghcr.io`.
- [x] Commit : `feat: describe the Azure hosting with Terraform`

**Terminé quand** : un second `terraform plan` répond `No changes`.

## Étape 3 — Créer test et pré-production

- [x] Créer deux projets Neon, `flowlens-test` et `flowlens-preprod` : Francfort, même version de PostgreSQL que la production, sans *pooling*. *(PostgreSQL 16. Les adresses copiées contenaient `-pooler` : retiré du nom d'hôte.)*
- [x] Générer `DataProtection__Secret` et `Jwt__SigningKey` pour chacun avec `random_bytes` (48 octets, base64). Créer une clé Brevo par environnement ; le quota de 300 e-mails par jour reste commun. *(Clés limitées aux e-mails transactionnels.)*
- [x] Appeler le module deux fois : `always_on = false`, `health_check_path = null` (des contrôles réguliers garderaient le site éveillé).
- [x] `terraform plan` : **2 sites ajoutés, 0 to change, 0 to destroy**, plus les secrets générés. Puis `apply`. *(6 ajoutés, 0 modifié, 0 supprimé ; second `plan` : `No changes`.)*
- [ ] Vérifier sur chaque site : `/health`, inscription, e-mail dont le lien mène au **même** site, connexion. Un compte créé en test ne doit pas exister en production. *(`/health` et `/version.txt` vérifiés sur les trois sites ; inscription, e-mail et connexion à faire par l'utilisateur.)*
- [x] Regarder la mémoire du plan B1 avec les trois sites actifs. Au-dessus de 85 % : arrêter le site de test hors usage, ou revoir le choix du plan. *(77 % avant, jusqu'à 89 % après la création, 83 % après 30 minutes sans visite. Décidé : arrêt à la main hors usage.)*
- [x] Après 30 minutes sans visite, vérifier dans Neon que les deux nouvelles bases dorment. Sinon, arrêter ces sites hors usage. *(Vérifié le 30/12 : elles ne dorment pas, et les deux sites restent chargés. L'utilisateur les arrête à la main quand il a fini.)*
- [x] Commit : `feat: add the test and pre-production sites`

**Terminé quand** : trois adresses répondent, avec trois bases séparées.

## Étape 4 — Faire passer chaque version par les trois sites

**Avant chaque fusion** : démarrer `flowlens-og-test` et `flowlens-og-preprod` s'ils sont arrêtés. Un site arrêté bloque la chaîne avant la production.

**`deploy.yml`** (`workflow_call`) — entrées : `environment`, `commit`, `image`. Il reprend le job `deploy` actuel : dépôt de l'image, puis attente de `/version.txt` et `/health`.

*30/12 : `deploy.yml`, `cd.yml` et `ci.yml` écrits et contrôlés sur le PC, branche `ci/three-environments`. Les cases seront cochées après l'essai en ligne.*

- [ ] Dans chaque environnement GitHub, enregistrer `AZURE_WEBAPP_NAME`, `AZURE_WEBAPP_URL` et `AZURE_WEBAPP_PUBLISH_PROFILE`.
- [ ] **Ensuite, supprimer ces trois valeurs au niveau du dépôt.** Sinon, un réglage oublié en test prendrait celui de production. Fusionner l'étape 4 juste après : entre les deux, l'ancien CD ne déploie plus.
- [ ] `production` : ajouter les deux membres comme *required reviewers*, limiter à `main`. Laisser **Prevent self-review** décoché, pour ne pas être bloqué si l'autre est absent.
- [ ] `deploy.yml` : échouer tout de suite si l'une des trois valeurs est vide.
- [ ] `cd.yml` : `image` → `test` → `preprod` → `production`, chacun avec `needs` sur le précédent et `secrets: inherit`.
- [ ] Déplacer `concurrency` du workflow vers chaque déploiement (`deploy-<environnement>`) : une version en attente d'accord ne doit pas bloquer les suivantes en test.
- [ ] `ci.yml` : job `terraform` avec `fmt -check`, `init -backend=false`, `validate`. Aucun accès à Azure.
- [ ] Commit : `ci: promote one image through test, preprod and production`

**Vérifications en ligne**
- [ ] Après une fusion, test et pré-production affichent le nouveau commit ; la production garde l'ancien jusqu'à l'accord.
- [ ] Après l'accord, les trois `/version.txt` sont identiques.
- [ ] Une version qui ne démarre pas (essai sur une branche jetable, déployée en test seulement) arrête la chaîne avant la pré-production.
- [ ] Une seconde fusion pendant l'attente arrive bien en test. Refuser ensuite l'ancienne demande : l'accepter après la nouvelle ferait reculer la production.
- [ ] Après « Resynchroniser », les métriques DORA ne comptent que `production`. Regarder aussi le statut GitHub d'un déploiement refusé : s'il est `failure` ou `error`, il compterait à tort comme un échec de production.

## Étape 5 — Documenter et préparer l'oral

- [ ] Mettre à jour `06-deploiement.md`, `02-projet-detaille.md`, le README, le journal des décisions et `memory-bank`.
- [ ] Démontrer la reconstruction : supprimer puis recréer **le site de test uniquement** (`terraform apply -replace=…`), puis remettre son profil de publication dans GitHub.
- [ ] Écrire les questions probables et leurs réponses.
- [ ] Commit : `docs: document Terraform and the three environments`

---

## 5. Risques

| Risque | Protection |
|---|---|
| Terraform supprime ou recrée la production | Verrou Azure, import sans changement, lecture du `plan` |
| Un secret fuit par le *state* | Stockage privé, fichiers ignorés par Git, Gitleaks |
| Le test déploie en production par erreur | Valeurs par environnement, aucune au niveau du dépôt |
| Une migration casse la base | Essayée sur deux bases avant. Revenir à une ancienne image n'annule pas une migration |
| Les trois sites manquent de mémoire | Mesure à l'étape 3 ; le site de test peut être arrêté |
| L'abonnement étudiant refuse une création | Réutilisation du plan existant ; seul le stockage est nouveau, région à adapter |

## 6. Revenir en arrière

- **Étape 2** : `terraform state rm` fait oublier une ressource à Terraform sans la supprimer.
- **Étape 3** : retirer les deux appels du module supprime test et pré-production, jamais la production.
- **Étape 4** : remettre les trois valeurs au niveau du dépôt et annuler la PR avec `git revert`.

## 7. Décisions prises (28/12/2026)

1. **Un seul plan B1 partagé** par les trois sites. Trois plans séparés sont écartés : environ 2 mois de crédit au lieu de 7.
2. **Commencer maintenant**, par l'étape 1. Les installations et les commandes Git restent soumises à accord.

## Sources

- [Neon : limites de l'offre gratuite](https://neon.com/faqs/free-plan-limits-and-quotas)
- [Azure : prix d'App Service](https://azure.microsoft.com/en-us/pricing/details/app-service/linux/)
- [GitHub : environnements et accords](https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments)
- [GitHub : workflows réutilisables](https://docs.github.com/en/actions/how-tos/reuse-automations/reuse-workflows)
- [Terraform : `azurerm_linux_web_app`](https://registry.terraform.io/providers/hashicorp/azurerm/latest/docs/resources/linux_web_app)
