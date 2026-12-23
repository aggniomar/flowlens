# FlowLens — Guide de mise en ligne (Azure)

## 1. Ce qui est installé où

```text
Fusion sur main → CI (tests) → CD : construit l'image, la démarre pour l'essayer, la publie sur GHCR
                                 └→ Azure App Service télécharge cette image et la lance
                                        ├─ Neon (PostgreSQL)             : les données
                                        ├─ Brevo                         : les e-mails
                                        └─ GitHub / GitLab               : les dépôts analysés
```

Une seule image contient le site et l'API. Ils partagent la même adresse, ce qu'exige le cookie de session (`SameSite=Strict`).

| Service | Taille | Coût |
|---|---|---|
| App Service (Linux) | B1 | Environ 13 $ par mois, pris sur le crédit de 100 $ |
| Neon (PostgreSQL, Francfort) | Gratuit | Temps de calcul et stockage limités par mois |
| Brevo | Gratuit | 300 e-mails par jour |

Toujours vérifier le prix affiché par Azure avant **Create**. Les libellés du portail peuvent légèrement changer.

**Région du site : Austria East.** Notre abonnement étudiant n'autorise que cinq régions, et chaque service peut en refuser certaines. La base est à Francfort, dans une région voisine.

**Site en ligne** : <https://flowlens-og-abfheubddnhfdhgf.austriaeast-01.azurewebsites.net>

## 2. Alerte de budget

1. <https://portal.azure.com> → chercher **Cost Management** → **Budgets** → **Add**.
2. Nom `flowlens`, période mensuelle, montant `20`.
3. Alertes à 50 % et 90 %, avec votre adresse e-mail → **Create**.

L'alerte prévient, elle n'arrête rien.

## 3. Rendre l'image publique

> Déjà fait : image publiée et téléchargeable sans mot de passe depuis le 22/12/2026. Passer à l'étape 4.

Après la fusion de la PR, attendre que **Actions → CD** soit vert (`deploy` est ignoré, c'est normal : Azure n'existe pas encore). Puis :

1. Profil GitHub → **Packages** → `flowlens` → **Package settings**.
2. **Change visibility** → **Public** → confirmer.

L'image ne contient aucun secret. Publique, Azure la télécharge sans mot de passe.

## 4. PostgreSQL (Neon)

> Prévue sur Azure, la base est chez Neon : notre abonnement étudiant n'a pas pu créer de serveur B1ms (région refusée en Germany West Central, `SkuNotAvailable`, puis `RegionalAllocationFailed` : plus de capacité). C'est toujours du PostgreSQL : seule la chaîne de connexion change.

1. <https://neon.com> → créer un compte → **New Project** → nom `flowlens`, PostgreSQL **16** si le choix est proposé, région **Frankfurt**.
2. **Connect** → **Connection pooling** désactivé : Hangfire garde des verrous liés à sa connexion. L'adresse ne doit pas contenir `-pooler`.
3. Liste **Connection string** → choisir **.NET** → **Show password** → copier. C'est un secret.

La chaîne doit commencer par `Host=` : Npgsql ne lit pas les adresses `postgresql://`.

```text
Host=<serveur>.eu-central-1.aws.neon.tech;Database=neondb;Username=neondb_owner;Password=<mot de passe>;SSL Mode=Require
```

Les tables sont créées par l'application à son premier démarrage. L'offre gratuite limite le temps de calcul par mois, et nos tâches de fond peuvent garder la base éveillée : surveiller **Usage** dans Neon.

## 5. Brevo (e-mails)

1. <https://www.brevo.com> → créer un compte gratuit.
2. **Senders, Domains & Dedicated IPs** → **Senders** → **Add a sender** → votre adresse → saisir le code reçu.
3. **SMTP & API** → **API Keys** → **Generate a new API key** → la copier. C'est un secret.
4. **Security** → **Authorized IPs** : laisser le blocage **désactivé**, sinon les appels venant d'Azure sont refusés.

Avec une adresse Gmail, Brevo affiche « Not compliant » : l'envoi fonctionne, mais l'e-mail arrive dans les indésirables (constaté le 23/12). La vraie solution est un domaine à nous, authentifié avec SPF, DKIM et DMARC.

## 6. Jeton GitHub (recommandé)

Sans jeton, GitHub limite à 60 requêtes par heure, avec un jeton à 5 000.

GitHub → **Settings** → **Developer settings** → **Personal access tokens** → **Fine-grained tokens** → **Generate new token** → accès **Public repositories (read-only)**, aucune autre permission.

## 7. Deux secrets à générer

Lancer cette commande **deux fois** et garder les deux résultats :

```powershell
$b = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
```

## 8. App Service (le site)

1. Chercher **App Services** → **Create** → **Web App**.
2. Groupe `flowlens-rg`, nom `flowlens-og`, **Publish : Container**, **Linux**, **Austria East**. Onglet **Database** : aucune.
3. **Pricing plan** → **Create new** → **Basic B1**.
4. Onglet **Container** : si **Sidecar support** est proposé, choisir **Disabled**. Source **Other container registries**, accès **Public**, serveur `https://ghcr.io`, image `aggniomar/flowlens:main`, port `10000` s'il est demandé.
5. **Review + create** → vérifier le prix → **Create**.
6. Ouvrir le site → **Overview** → copier **Default domain**.

Le site affiche une erreur tant que l'étape 9 n'est pas faite.

## 9. Réglages du site

**Settings → Environment variables → App settings → Add**, puis **Apply** et **Confirm** (laisser **Deployment slot setting** décoché) :

| Nom | Valeur |
|---|---|
| `WEBSITES_PORT` | `10000` |
| `ConnectionStrings__Default` | la chaîne de l'étape 4 |
| `DataProtection__Secret` | premier secret généré |
| `Jwt__SigningKey` | second secret généré |
| `App__FrontendUrl` | `https://` + le Default domain, sans `/` à la fin |
| `Brevo__ApiKey` | la clé Brevo |
| `Brevo__From` | l'adresse vérifiée dans Brevo |
| `GitHub__PlatformToken` | le jeton GitHub |
| `BackgroundJobs__WorkerCount` | `2` |

Puis **Settings → Configuration → General settings** : **Always On** à **On**, **HTTPS Only** à **On**, **SCM Basic Auth Publishing Credentials** à **On** → **Save**.

Enfin **Monitoring → Health check** → **Enable** → chemin `/health`.

Ne jamais mettre ces valeurs dans Git, une capture d'écran ou un message. Ne pas changer `DataProtection__Secret` ensuite : les jetons déjà enregistrés deviendraient illisibles.

## 10. Relier GitHub à Azure

1. Azure, page du site → **Overview** → menu **···** à droite de **Refresh** → **Download publish profile**. Ce fichier est un secret.
2. GitHub, dépôt → **Settings** → **Secrets and variables** → **Actions**.
3. **Secrets** → **New repository secret** → `AZURE_WEBAPP_PUBLISH_PROFILE` → tout le contenu du fichier.
4. **Variables** → **New repository variable**, deux fois :
   - `AZURE_WEBAPP_NAME` : le nom du site ;
   - `AZURE_WEBAPP_URL` : la même valeur que `App__FrontendUrl`.
5. Supprimer le fichier téléchargé.
6. **Actions** → **CD** → **Run workflow** → `main`.

Ensuite, chaque fusion sur `main` met le site à jour toute seule.

## 11. Vérifier

1. `https://<adresse>/health` affiche `Healthy`.
2. `https://<adresse>/version.txt` affiche le dernier commit de `main`.
3. Inscription, e-mail reçu (regarder aussi les indésirables), confirmation, connexion.
4. Création d'un projet avec le lien de notre dépôt, analyse, choix de « Tout ».

La base en ligne est neuve : les comptes créés en local n'y sont pas.

## 12. En cas de problème

Les messages se lisent dans Azure : page du site → **Log stream**.

| Symptôme | Cause probable |
|---|---|
| `RequestDisallowedByAzure`, ou « not allowed to provision » | Région refusée pour ce service : essayer une autre région autorisée |
| `SkuNotAvailable`, `RegionalAllocationFailed` | Taille absente ou sans capacité dans cette région : changer de région, ou utiliser Neon pour la base |
| L'image n'est pas téléchargée | Paquet GHCR encore privé (étape 3) |
| `Set DataProtection__Secret…` | Variable absente ou mal orthographiée (deux tirets bas) |
| `Jwt:SigningKey must be at least 32 bytes` | Clé absente ou trop courte |
| Le conteneur ne répond pas au démarrage | `WEBSITES_PORT` absent |
| Connexion à la base refusée | Mot de passe incorrect, ou chaîne au format `postgresql://` au lieu de .NET |
| « L'hébergeur ne répond pas » à l'ajout d'un dépôt | Réponse trop lente de GitHub : réessayer |
| `Brevo refused an e-mail: 401` | Clé API incorrecte, ou adresse IP à autoriser dans Brevo |
| `Brevo refused an e-mail: 400` | Expéditeur non vérifié |
| `deploy` échoue sur le profil de publication | **SCM Basic Auth** désactivé, ou profil téléchargé avant son activation |
| `deploy` réussit mais la version ne change pas | **Sidecar support** activé : le désactiver dans **Deployment Center** |

## 13. Revenir en arrière

Annuler le changement avec `git revert` dans une nouvelle PR : le CD remet l'ancienne version. Pour aller plus vite, dans **Deployment Center**, remplacer `main` dans le nom de l'image par l'identifiant d'un ancien commit. Un retour en arrière n'annule pas une migration de base de données.

## 14. Dépenses et plan de secours

- Pour ne plus rien payer après la soutenance, supprimer le groupe `flowlens-rg` : **le site et ses données disparaissent définitivement**. Arrêter seulement le site ne suffit pas, le plan B1 reste facturé.
- La base Neon est séparée : supprimer aussi le projet `flowlens` dans Neon.
- Si Azure bloque, la même image fonctionne sur Render avec la même base Neon : voir la [version précédente de ce guide](https://github.com/aggniomar/flowlens/blob/1ca322d/docs/06-deploiement.md).
