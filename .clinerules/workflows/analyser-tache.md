# /analyser-tache.md : comprendre la prochaine case avant de coder

À utiliser en **mode Plan**, au début de chaque case. Ne modifie aucun fichier pendant ce workflow.

1. Lis `memory-bank/activeContext.md` et `memory-bank/progress.md`.
2. Lis le tableau « Où en sommes-nous ? » de `docs/03-etapes-de-realisation.md` et trouve la **première case non cochée** de la phase en cours (ou celle que l'utilisateur a nommée).
3. Cherche dans `docs/01-cahier-des-charges.md` les exigences citées par la case (EF-xx, RG-xx) et dans `docs/02-projet-detaille.md` la section correspondante (modèle de données §5, API §9, frontend §10). Lis seulement ces passages.
4. Ouvre les fichiers modèles indiqués dans `.clinerules/backend-patterns.md` ou `frontend-patterns.md`.
5. Vérifie la branche : `git status -sb`. Si tu es sur `main`, prévois de créer une branche.
6. Réponds avec ce plan, **puis attends l'accord** :
   - la case visée (texte exact) et les exigences ;
   - la liste des fichiers à **créer** et à **modifier** (chemins complets) ;
   - les commandes que tu lanceras (build, migration, tests) ;
   - les tests que tu ajouteras ;
   - ce que tu ne sais pas (pose la question au lieu d'inventer).
