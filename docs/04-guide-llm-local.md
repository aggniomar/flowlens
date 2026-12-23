# FlowLens — Guide d'installation de l'assistant IA local

> Objectif : avoir dans VS Code un assistant de code qui tourne **sur votre PC**, sans abonnement, et qui suit la checklist [`03-etapes-de-realisation.md`](03-etapes-de-realisation.md) étape par étape.
>
> Machine visée : Windows 11, Ryzen 5 7600, 32 Go de RAM, RTX 5060 Ti 16 Go.
>
> Vérifié en décembre 2026. Les noms de modèles et les menus peuvent changer : en cas de doute, la référence est la documentation officielle (liens en bas de page).

## 1. Ce qu'on installe

| Outil | Rôle |
|---|---|
| **Ollama** | Le « moteur » qui fait tourner le modèle sur la carte graphique et expose une API locale sur `http://localhost:11434`. |
| **qwen3-coder:30b** | Le modèle principal (spécialisé code, capable d'utiliser des outils : lire/écrire des fichiers, lancer des commandes). |
| **gpt-oss:20b** | Modèle de secours, plus léger, qui tient entièrement dans 16 Go de VRAM. |
| **VS Code + Cline** | L'agent : il lit votre projet, propose des modifications de fichiers et des commandes, et attend votre validation. |
| **Continue** (optionnel) | L'autocomplétion pendant la frappe, avec un tout petit modèle. |

### Pourquoi ces modèles sur votre carte ?

- `qwen3-coder:30b` pèse environ **19 Go** (quantification Q4_K_M) : il ne tient pas entièrement dans les 16 Go de la carte. Ollama place automatiquement une partie des couches en RAM. Comme c'est un modèle *MoE* (environ 3 milliards de paramètres actifs par mot généré), il reste utilisable, mais il sera plus lent qu'un modèle entièrement sur GPU. Vos 32 Go de RAM suffisent, à condition de ne pas avoir trop d'applications lourdes ouvertes.
- `gpt-oss:20b` tient sur la carte et répond plus vite. Utilisez-le si `qwen3-coder:30b` est trop lent pour vous.
- **À éviter avec Cline** : `qwen2.5-coder` (7b/14b). Des utilisateurs signalent en 2026 une boucle où le modèle répète des appels d'outils au format JSON que Cline ne reconnaît pas. Il reste correct pour l'autocomplétion (section 6).

## 2. Installer Ollama

1. Mettre à jour le pilote NVIDIA (GeForce Experience / NVIDIA App, ou nvidia.com). Les RTX 50 exigent un pilote récent.
2. Télécharger Ollama pour Windows sur **ollama.com/download** et l'installer. Il se lance en arrière-plan (icône du lama dans la barre des tâches).
3. Vérifier dans un terminal PowerShell :

```powershell
ollama --version
ollama list
```

4. Télécharger les modèles (≈ 19 Go + 13 Go, prévoir du temps et de la place sur le disque) :

```powershell
ollama pull qwen3-coder:30b
ollama pull gpt-oss:20b
```

5. Tester :

```powershell
ollama run qwen3-coder:30b "Écris une méthode C# qui calcule une médiane."
```

Tapez `/bye` pour quitter.

## 3. Régler la taille du contexte (étape importante)

Le **contexte** est la quantité de texte (code, fichiers, conversation) que le modèle garde en tête. Avec moins de 24 Go de VRAM, Ollama utilise par défaut seulement **4 096 jetons**, ce qui est beaucoup trop peu pour un agent : Cline perd le fil, oublie les fichiers ou tourne en rond. Cline recommande **au moins 32K**.

### Option A — Réglages d'Ollama (le plus simple)

Ouvrez l'application Ollama → **Settings** → **Context length**, choisissez **32k**, puis redémarrez Ollama.

### Option B — Variables d'environnement (si l'option A n'existe pas dans votre version)

Dans PowerShell :

```powershell
setx OLLAMA_CONTEXT_LENGTH 32768
setx OLLAMA_FLASH_ATTENTION 1
setx OLLAMA_KV_CACHE_TYPE q8_0
```

Puis quittez Ollama (clic droit sur l'icône → *Quit*) et relancez-le. `OLLAMA_KV_CACHE_TYPE=q8_0` divise environ par deux la mémoire utilisée par le contexte sans perte de qualité notable ; il ne fonctionne qu'avec `OLLAMA_FLASH_ATTENTION=1`.

### Option C — Créer une variante du modèle avec son contexte

Créez un fichier `Modelfile` (sans extension) :

```text
FROM qwen3-coder:30b
PARAMETER num_ctx 32768
```

Puis :

```powershell
ollama create qwen3-coder-32k -f Modelfile
```

Utilisez ensuite `qwen3-coder-32k` dans Cline.

### Vérifier

Envoyez une première requête depuis Cline, puis :

```powershell
ollama ps
```

La colonne `PROCESSOR` indique par exemple `35%/65% CPU/GPU`. Plus la part GPU est grande, plus c'est rapide. Si c'est trop lent, essayez 24k de contexte, ou passez sur `gpt-oss:20b` (qui devrait afficher `100% GPU`).

## 4. Installer VS Code et Cline

1. Installer **VS Code** (code.visualstudio.com) et les extensions **C# Dev Kit**, **Oxc** (oxlint), **Prettier**.
2. Dans l'onglet Extensions, chercher **Cline** (éditeur : *Cline Bot Inc.*), installer.
3. Ouvrir Cline (icône dans la barre latérale) → ⚙️ **Settings** → **API Configuration** :

| Champ | Valeur |
|---|---|
| API Provider | `Ollama` |
| Base URL | `http://localhost:11434` (valeur par défaut) |
| Model | `qwen3-coder:30b` (ou `qwen3-coder-32k` si option C) |
| Context Window | `32768` (la même valeur que dans Ollama) |

4. **Settings → Features** : cocher **Use Compact Prompt**. Cline envoie alors des instructions plus courtes, adaptées aux modèles locaux.
5. **Auto-approve** : laissez désactivé au début. Autorisez au plus « lire les fichiers ». Validez vous-même chaque écriture de fichier et chaque commande.
6. Tester : ouvrez un dossier vide et demandez « Crée un fichier hello.txt qui contient Bonjour ». Une carte *Approve / Reject* doit apparaître. Si le modèle répond par du texte JSON en boucle, voir la section 8.

## 5. Installer les règles du projet (`.clinerules`)

Le fichier [`clinerules-flowlens.md`](clinerules-flowlens.md) contient tout ce que l'assistant doit savoir sur FlowLens : la pile, l'architecture, les conventions et la règle « une case de la checklist à la fois ».

Une fois le dépôt `flowlens` créé :

```text
flowlens/
├── .clinerules/
│   └── flowlens.md        ← copie de clinerules-flowlens.md
└── docs/
    ├── 01-cahier-des-charges.md
    ├── 02-projet-detaille.md
    └── 03-etapes-de-realisation.md
```

Cline lit automatiquement les fichiers du dossier `.clinerules/` au début de chaque nouvelle tâche. Après une modification des règles : `Ctrl+Shift+P` → **Developer: Reload Window**, puis démarrer une **nouvelle** tâche.

## 6. (Optionnel) Autocomplétion avec Continue

1. Installer l'extension **Continue**.
2. Télécharger un petit modèle d'autocomplétion :

```powershell
ollama pull qwen2.5-coder:1.5b-base
```

3. Ouvrir `%USERPROFILE%\.continue\config.yaml` (ou via les réglages de Continue) et mettre :

```yaml
name: FlowLens local
version: 1.0.0
schema: v1
models:
  - name: Autocomplétion locale
    provider: ollama
    model: qwen2.5-coder:1.5b-base
    roles:
      - autocomplete
```

Ce modèle occupe environ 1 Go et peut tourner en même temps que le modèle de Cline. Si la carte sature, désactivez l'autocomplétion pendant les grosses tâches Cline.

## 7. Méthode de travail avec la checklist

1. **Une case = une tâche Cline.** Ouvrez une nouvelle tâche pour chaque case de `03-etapes-de-realisation.md`. Un contexte court rend le modèle local bien plus fiable.
2. **Commencez en mode Plan.** Exemple de demande :
   > Lis `docs/03-etapes-de-realisation.md`, trouve la première case non cochée de la phase en cours, et propose un plan pour la réaliser. Ne modifie rien.
3. Relisez le plan, corrigez-le si besoin, puis passez en mode **Act**.
4. **Relisez chaque modification** avant d'accepter. Un modèle local de 30B se trompe plus souvent qu'un grand modèle en ligne : erreurs d'API .NET, versions de paquets inventées, fichiers oubliés.
5. **Vérifiez vous-même** : `dotnet build`, `dotnet test`, `npm run lint`, `npm run test`. Une étape n'est terminée que si tout passe.
6. **Commit + PR** pour chaque case (Conventional Commits), puis cochez la case et mettez à jour le tableau « Où en sommes-nous ? ».
7. Si Cline tourne en rond après 2 ou 3 essais : arrêtez la tâche, découpez l'étape en morceaux plus petits, ou écrivez ce morceau à la main.
8. **Jamais de secret dans la conversation** (mots de passe, jetons GitHub, clés SMTP). Utilisez `dotnet user-secrets` et les variables d'environnement.

Exemples de demandes efficaces :

- « Réalise uniquement la case 1.3 "POST /auth/register". Respecte l'architecture décrite dans `docs/02-projet-detaille.md` §3. Écris aussi les tests. »
- « Les tests `RegisterTests` échouent avec cette erreur : […]. Corrige sans modifier les tests. »
- « Explique-moi ce que fait ce fichier `ci.yml`, ligne par ligne. »

## 8. Dépannage

| Problème | Solution |
|---|---|
| Cline : « connection refused » | Vérifier qu'Ollama tourne (icône) et que `http://localhost:11434` répond dans le navigateur (« Ollama is running »). |
| Modèle absent de la liste | `ollama list` ; sinon `ollama pull <modèle>`. Taper le nom à la main dans Cline. |
| Le modèle oublie ce qu'il faisait | Contexte trop petit : refaire la section 3 et mettre la même valeur dans Cline. Démarrer une nouvelle tâche. |
| Le modèle répète du JSON en boucle | Vérifier que le modèle n'est pas `qwen2.5-coder`. La règle « format des outils » de `.clinerules` aide aussi. Recharger VS Code et ouvrir une nouvelle tâche. |
| Très lent | `ollama ps` : si la part CPU est grande, réduire le contexte à 24k, fermer les applications lourdes, ou passer à `gpt-oss:20b`. |
| Erreur de mémoire / plantage | Fermer Chrome, Docker, etc. ; `OLLAMA_KV_CACHE_TYPE=q8_0` ; réduire le contexte. |
| Les règles ne sont pas prises en compte | Le dossier doit s'appeler exactement `.clinerules` à la racine du projet ouvert dans VS Code ; recharger la fenêtre ; nouvelle tâche. |

## Sources

- Ollama + Cline : https://docs.ollama.com/integrations/cline
- Cline + Ollama : https://docs.cline.bot/provider-config/ollama
- Modèle qwen3-coder : https://ollama.com/library/qwen3-coder
- Contexte et cache KV sur GPU 12-16 Go : https://startdebugging.net/2026/11/how-to-run-opencode-with-ollama-on-a-12-16-gb-gpu/
- Boucle JSON qwen2.5-coder dans Cline : https://dev.to/jovan_chan_9500711396d4e6/cline-ollama-stuck-in-a-loop-in-2026-the-qwen25-coder-json-tool-call-bug-and-the-90-second-98i
