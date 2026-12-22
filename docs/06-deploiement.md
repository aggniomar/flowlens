# FlowLens — Guide de mise en ligne

## 1. Ce qui est installé où

```text
GitHub (main)  →  Render construit l'image (Dockerfile)  →  conteneur FlowLens (site + API)
                                                              ├─ Neon   : base PostgreSQL
                                                              ├─ Brevo  : e-mails
                                                              └─ GitHub / GitLab : données analysées
```

Une seule image contient le site et l'API. Ils partagent la même adresse, ce qu'exige le cookie de session (`SameSite=Strict`).

| Service | Limite de l'offre gratuite |
|---|---|
| Render | Le site s'endort après 15 min sans visite ; environ 1 min pour se réveiller |
| Neon | 1 Go de données |
| Brevo | 300 e-mails par jour |

Pendant le sommeil, aucune tâche de fond ne tourne : ouvrir le site quelques minutes avant une démonstration.

## 2. Neon (base de données)

1. Ouvrir <https://neon.com> → **Sign up** → **Continue with GitHub**.
2. **New Project** → nom `flowlens` → région européenne (Francfort) → **Create**.
3. **Connect** → désactiver **Connection pooling** → choisir le format **.NET**.
4. Copier la chaîne (`Host=…;Database=…;Username=…;Password=…;…`). C'est un secret.

Le mode « pooling » est désactivé car Hangfire garde des verrous liés à sa connexion.

## 3. Brevo (e-mails)

1. Ouvrir <https://www.brevo.com> → créer un compte gratuit.
2. **Senders, Domains & Dedicated IPs** → **Senders** → **Add a sender** → votre adresse → saisir le code reçu.
3. **SMTP & API** → **API Keys** → **Generate a new API key** → la copier. C'est un secret.

Nous utilisons l'API web de Brevo, pas SMTP : l'offre gratuite de Render bloque les ports SMTP.

## 4. Jeton GitHub (recommandé)

Sans jeton, GitHub limite à 60 requêtes par heure, avec un jeton à 5 000.

GitHub → **Settings** → **Developer settings** → **Personal access tokens** → **Fine-grained tokens** → **Generate new token** → accès **Public repositories (read-only)**, aucune autre permission.

## 5. Deux secrets à générer

Lancer cette commande **deux fois** et garder les deux résultats, un par secret :

```powershell
$b = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
```

## 6. Render (le site)

1. Ouvrir <https://render.com> → **Get Started** → **GitHub**.
2. **New** → **Web Service** → autoriser l'accès au seul dépôt `flowlens` → le choisir.
3. Nom `flowlens`, branche `main`, langage **Docker**, région **Frankfurt**, type **Free**.
4. **Environment Variables** :

| Nom | Valeur |
|---|---|
| `ConnectionStrings__Default` | la chaîne de Neon |
| `DataProtection__Secret` | premier secret généré |
| `Jwt__SigningKey` | second secret généré |
| `Brevo__ApiKey` | la clé Brevo |
| `Brevo__From` | l'adresse vérifiée dans Brevo |
| `GitHub__PlatformToken` | le jeton GitHub |
| `RateLimiting__AuthPermitLimit` | `60` |
| `BackgroundJobs__WorkerCount` | `2` |

5. **Advanced** → **Health Check Path** : `/health`. **Auto-Deploy** : après la réussite des contrôles CI, si le choix est proposé.
6. **Create Web Service**, puis attendre l'état **Live**.

Ne jamais mettre ces valeurs dans Git, une capture d'écran ou un message. Ne pas changer `DataProtection__Secret` ensuite : les jetons déjà enregistrés deviendraient illisibles.

## 7. Vérifier

1. `https://<adresse>/health` affiche `Healthy`.
2. Inscription, e-mail reçu (regarder aussi les indésirables), confirmation, connexion.
3. Création d'un projet avec le lien de notre dépôt, analyse, choix de « Tout ».

La base en ligne est neuve : les comptes créés en local n'y sont pas.

## 8. En cas de problème

| Symptôme | Cause probable |
|---|---|
| `Set DataProtection__Secret…` dans les journaux | Variable absente ou mal orthographiée (deux tirets bas) |
| `Jwt:SigningKey must be at least 32 bytes` | Clé absente ou trop courte |
| `Brevo refused an e-mail: 401` | Clé API incorrecte, ou adresse IP à autoriser dans Brevo |
| `Brevo refused an e-mail: 400` | Expéditeur non vérifié |
| Première page très lente | Le service se réveille |
| « Quota de l'API GitHub atteint » | `GitHub__PlatformToken` absent |

## 9. Revenir en arrière

Dans Render, **Events** → un déploiement précédent → **Rollback**. Puis corriger dans Git avec une nouvelle PR. Un retour en arrière n'annule pas une migration de base de données.

## 10. Tester l'image sur son PC

Docker Desktop doit être lancé :

```powershell
docker build -t flowlens:local .
```
