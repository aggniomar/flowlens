# Contexte actuel (à réécrire à la fin de chaque tâche)

- Date : 15/12/2026.
- Phase 1 (comptes) terminée et fusionnée sur `main` (PR #7) : inscription personnel + entreprise, confirmation par e-mail (Mailpit), connexion JWT + refresh, mot de passe oublié, profil, page « Mes projets » vide.
- Reste pour la Phase 1 : répétition de la démonstration de la séance 1 et tag `v0.1.0` (fait par les humains).
- **Prochaine case** : Phase 2, 2.1 « Entité `Project` (nom, description, état VIDE / EN_ANALYSE / PRÊT / ERREUR / ACCÈS_PERDU), unicité `(user_id, name)` ; migration ».
- Décisions : enum d'état stocké en texte ; route frontend des projets = `/projects` ; erreurs API en français.
