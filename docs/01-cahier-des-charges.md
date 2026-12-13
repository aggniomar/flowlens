---
title: "FlowLens — Cahier des Charges Fonctionnel et Technique"
subtitle: "Plateforme web d'analyse des dépôts Git (GitHub, GitLab, Bitbucket, auto-hébergés) : indicateurs d'activité et métriques DORA"
author: "AGGNI Omar & EZZAARI Yassir — Projet de Fin d'Année, Génie Informatique & DevOps"
date: "Version 3.2 — Décembre 2026"
lang: fr-FR
---

# Fiche du document

| Élément | Valeur |
|---|---|
| Projet | FlowLens (anciennement « DORA Metrics Hub ») |
| Nature | Projet de Fin d'Année (PFA) |
| Équipe | AGGNI Omar, EZZAARI Yassir (binôme) |
| Version | 3.2 (remplace la v2 basée sur Spring Boot et les rôles Enseignant/Étudiant) |
| Statut | Validé pour réalisation |
| Pile retenue | ASP.NET Core (C#) + React + PostgreSQL (option A) |
| Fournisseurs MVP | GitHub, GitLab, Bitbucket, et les instances auto-hébergées GitLab et GitHub Enterprise Server |
| Échéances | Séances du 16/12/2026, 19/12/2026 et 26/12/2026 |

## Historique des versions

| Version | Changements principaux |
|---|---|
| 2.0 | Spring Boot / React / PostgreSQL, rôles Enseignant et Étudiant, GitHub uniquement, synchronisation manuelle, Docker Compose. |
| 3.0 | Backend ASP.NET Core (C#), inscription avec informations personnelles et entreprise, confirmation par e-mail, GitHub et GitLab, webhooks, extraction maximale de KPI, CI/CD GitHub Actions sans Docker Compose, socle DevSecOps. |
| 3.1 | Un seul type de compte : chaque utilisateur saisit **à la fois** ses informations personnelles et celles de son entreprise. L'utilisateur crée des **projets** et colle dans chacun le **lien** du dépôt ; la plateforme détecte seule le fournisseur et le caractère public/privé. **Suppression des invitations** et du partage par entreprise. **Bitbucket** et les **instances auto-hébergées** (GitLab, GitHub Enterprise Server) ajoutés au MVP. |
| 3.2 | Le produit est renommé **FlowLens** (dépôt `flowlens`, solution .NET `FlowLens.*`). Aucun changement fonctionnel. |

## Conventions

- **[HYP]** signale une hypothèse prise par l'équipe, à confirmer avec l'encadrant si besoin.
- Priorités selon la méthode **MoSCoW** : *Must* (indispensable au MVP), *Should* (important), *Could* (objectif bonus), *Won't* (hors périmètre de cette version).
- **MVP** (Minimum Viable Product) : le noyau livré et démontré au plus tard le 26/12/2026. Tout le reste est un **objectif bonus** (*stretch goal*), réalisé seulement si le temps le permet.

\newpage

# 1. Introduction générale

## 1.1 Contexte

Les équipes de développement, qu'il s'agisse d'entreprises, de startups ou de groupes de projet, hébergent leur code source sur des plateformes Git comme **GitHub**, **GitLab** ou **Bitbucket**, parfois sur leurs propres serveurs (instances auto-hébergées). Chaque dépôt accumule un historique riche et vérifiable : commits, branches, pull requests (GitHub, Bitbucket) ou merge requests (GitLab), revues de code, tickets, exécutions de pipelines CI, déploiements et versions publiées.

Ces informations restent dispersées entre plusieurs fournisseurs et de nombreux écrans. Une équipe qui veut mesurer objectivement sa performance de livraison doit consulter chaque outil séparément et reconstituer elle-même les chiffres.

Le programme **DORA** (DevOps Research and Assessment, Google Cloud) a défini un référentiel reconnu pour mesurer la performance de livraison logicielle. **FlowLens** est une plateforme web où l'utilisateur crée ses projets, colle le lien du dépôt de chacun, et obtient automatiquement un tableau de bord avec les métriques DORA et tous les indicateurs d'activité exploitables.

## 1.2 Problématique

> Comment permettre à un utilisateur de soumettre simplement le lien d'un dépôt Git, quel que soit son fournisseur (GitHub, GitLab, Bitbucket, instance auto-hébergée) et qu'il soit public ou privé, d'en collecter automatiquement et en continu les données, de les transformer en indicateurs fiables (métriques DORA et KPI d'activité), et de les restituer dans un tableau de bord clair et sécurisé ?

## 1.3 Objectifs

**Objectif général :** concevoir et réaliser une application web full-stack professionnelle (ASP.NET Core, React, PostgreSQL), livrée par un pipeline CI/CD et DevSecOps complet, qui analyse les dépôts d'un utilisateur et affiche leurs métriques DORA et leurs KPI.

| ID | Objectif spécifique | Critère de vérification |
|---|---|---|
| O1 | Permettre l'inscription d'un utilisateur avec ses informations personnelles **et** celles de son entreprise, confirmée par e-mail. | Un compte n'est actif qu'après clic sur le lien reçu par e-mail. |
| O2 | Permettre à l'utilisateur de créer, lister, modifier et supprimer ses projets. | Après connexion, l'utilisateur voit la liste de ses projets. |
| O3 | Analyser un dépôt à partir de son seul lien, avec détection automatique du fournisseur et de sa visibilité. | Un lien GitHub, GitLab, Bitbucket ou auto-hébergé est reconnu ; un jeton n'est demandé que pour un dépôt privé. |
| O4 | Collecter automatiquement les données via webhooks, avec resynchronisation planifiée et manuelle. | Un push sur le dépôt met à jour le tableau de bord sans action manuelle. |
| O5 | Calculer les métriques DORA avec une étiquette de fiabilité. | Chaque métrique affiche sa valeur et son badge (DIRECT, PROXY, INSUFFICIENT_DATA, UNAVAILABLE). |
| O6 | Calculer le maximum de KPI d'activité (commits, PR/MR, revues, tickets, CI, contributeurs…). | Le tableau de bord du projet présente les KPI du MVP (section 10). |
| O7 | Construire, tester, sécuriser et livrer l'application par un pipeline CI/CD/DevSecOps GitHub Actions. | Chaque push déclenche le pipeline et les contrôles de sécurité ; la branche `main` est toujours verte. |

\newpage

# 2. État de l'art et solutions existantes

## 2.1 Les métriques DORA

Le rapport DORA identifie des indicateurs corrélés à une livraison logicielle rapide et stable. Le référentiel actuel compte cinq métriques réparties en deux familles :

| Métrique DORA | Question métier | Famille |
|---|---|---|
| Change Lead Time (délai de mise en production) | Combien de temps entre l'écriture d'un changement et sa mise en production ? | Débit (Throughput) |
| Deployment Frequency (fréquence de déploiement) | À quelle fréquence l'équipe livre-t-elle en production ? | Débit (Throughput) |
| Failed Deployment Recovery Time (temps de rétablissement) | Combien de temps pour rétablir le service après un déploiement en échec ? | Débit (Throughput) |
| Change Failure Rate (taux d'échec des changements) | Quelle part des déploiements provoque un incident ? | Stabilité (Instability) |
| Deployment Rework Rate (taux de reprise) | Quelle part des déploiements sont des correctifs imprévus (hotfix, revert) ? | Stabilité (Instability) |

DORA est un cadre conceptuel, pas un logiciel. L'appliquer demande de définir des sources de données et des formules explicites. DORA recommande aussi de ne pas utiliser ces métriques pour classer ou sanctionner les équipes : ce sont des outils de diagnostic.

## 2.2 Limites d'une mesure DORA brute

Les définitions officielles supposent un environnement de production, un historique formel des déploiements et un outil de gestion d'incidents. Beaucoup de dépôts n'ont pas tout cela. La plateforme adopte donc une **architecture à deux niveaux** : des KPI d'activité exacts (calculables pour tout dépôt) et des métriques DORA calculées à partir de la meilleure source disponible, avec un badge qui indique si la mesure est directe ou approchée (*proxy*).

## 2.3 Solutions existantes

| Solution | Fonctionnalités | Limites par rapport à notre besoin |
|---|---|---|
| GitHub Insights | Statistiques de contributeurs et de commits par dépôt. | Un seul dépôt à la fois, GitHub uniquement, pas de métriques DORA. |
| GitLab Value Stream / DORA | Tableaux de bord DORA intégrés. | GitLab uniquement ; DORA réservé aux offres payantes (Ultimate). |
| Bitbucket Insights | Rapports de code et de pipelines. | Bitbucket uniquement, pas de métriques DORA complètes. |
| Apache DevLake | Agrégation multi-sources, tableaux de bord DORA (Grafana). | Lourd à installer et à configurer ; chaque source doit être configurée à la main, pas de simple « coller un lien ». |
| Four Keys (Google) | Pipeline open source calculant les quatre métriques historiques. | Projet archivé, dépendant de Google Cloud. |
| LinearB, Swarmia, Jellyfish | Plateformes SaaS d'« engineering intelligence ». | Payantes, fermées, données hébergées chez un tiers. |

## 2.4 Besoins identifiés

| ID | Besoin |
|---|---|
| B1 | Centraliser des dépôts de plusieurs fournisseurs dans une interface unique. |
| B2 | Disposer d'indicateurs chiffrés, objectifs et reproductibles. |
| B3 | Mettre à jour les données automatiquement, sans manipulation. |
| B4 | Analyser un dépôt à partir de son seul lien, sans configuration technique. |
| B5 | Être transparent sur le mode de calcul et la fiabilité de chaque métrique. |
| B6 | Protéger les données et les jetons d'accès aux dépôts privés. |

\newpage

# 3. Présentation de la solution proposée

## 3.1 Parcours utilisateur

1. **Inscription** : l'utilisateur remplit **un seul formulaire** en deux parties, toutes deux obligatoires :
   - *Informations personnelles* : prénom, nom, e-mail, mot de passe (+ confirmation), téléphone, poste occupé.
   - *Informations de l'entreprise* : raison sociale, secteur d'activité, taille, pays, ville, adresse, site web (optionnel), identifiant légal (ICE ou équivalent, optionnel).
2. **Confirmation** : il reçoit un e-mail contenant un lien de confirmation. Le compte n'est activé qu'après le clic.
3. **Connexion** : il se connecte avec son e-mail et son mot de passe.
4. **Liste des projets** : la page d'accueil affiche tous les projets qu'il a créés, avec pour chacun le fournisseur détecté, l'état de l'analyse et quelques indicateurs clés.
5. **Création d'un projet** : il clique sur « Nouveau projet », donne un nom (et une description optionnelle), puis colle le **lien du dépôt**.
6. **Détection automatique** : la plateforme reconnaît le fournisseur à partir du lien (GitHub, GitLab, Bitbucket ou instance auto-hébergée) et vérifie si le dépôt est public. S'il est privé, elle demande un jeton d'accès, sinon elle démarre directement.
7. **Analyse** : le backend collecte tout l'historique du dépôt en arrière-plan, puis calcule les indicateurs. Une barre de progression indique l'avancement.
8. **Tableau de bord** : en ouvrant le projet, l'utilisateur voit les métriques DORA, tous les KPI, des graphiques d'évolution et l'historique des synchronisations.
9. **Mise à jour continue** : à chaque événement (push, PR/MR, pipeline, release…), le fournisseur appelle le webhook et la plateforme met à jour les données. Sans webhook, une resynchronisation automatique a lieu toutes les heures.

## 3.2 Architecture d'indicateurs à deux niveaux

| Critère | Niveau 1 : KPI d'activité | Niveau 2 : métriques DORA |
|---|---|---|
| Contenu | Commits, contributeurs, PR/MR, revues, tickets, branches, CI, churn… | Les cinq métriques DORA. |
| Disponibilité | Toujours calculables pour un dépôt actif. | Dépendent des pratiques de l'équipe (CI, releases, environnements). |
| Fiabilité | Comptages exacts. | Mesure directe ou approchée, toujours badgée. |

## 3.3 Fournisseurs Git pris en charge

| Fournisseur | Exemple de lien | Statut |
|---|---|---|
| GitHub (github.com) | `https://github.com/org/depot` | **MVP (Must)** |
| GitLab (gitlab.com) | `https://gitlab.com/groupe/sous-groupe/depot` | **MVP (Must)** |
| Bitbucket Cloud (bitbucket.org) | `https://bitbucket.org/workspace/depot` | **MVP (Must)** |
| GitLab auto-hébergé (*self-managed*) | `https://gitlab.entreprise.ma/equipe/depot` | **MVP (Must)** |
| GitHub Enterprise Server (auto-hébergé) | `https://github.entreprise.ma/org/depot` | **MVP (Must)** : même API que GitHub, seule l'adresse change |
| Azure DevOps Repos (Microsoft) | `https://dev.azure.com/org/projet/_git/depot` | Objectif bonus (Could) |
| Bitbucket Data Center (auto-hébergé) | `https://bitbucket.entreprise.ma/projects/P/repos/depot` | Objectif bonus (Could) |
| Gitea / Forgejo (auto-hébergés) | `https://git.entreprise.ma/org/depot` | Objectif bonus (Could) |

L'architecture repose sur une interface `IGitProvider` : ajouter un fournisseur revient à écrire un nouvel adaptateur sans modifier le reste du code. Le détecteur de lien sait déjà reconnaître les fournisseurs « bonus » et affiche « Fournisseur reconnu, pas encore pris en charge » tant que leur adaptateur n'est pas écrit.

\newpage

# 4. Périmètre du projet

## 4.1 Périmètre MVP et objectifs bonus

Le MVP est ce qui doit être démontré au plus tard le 26/12/2026. Les objectifs bonus sont « tout le reste » : des fonctionnalités prévues dans la conception mais réalisées seulement si le MVP est terminé.

| ID | Fonctionnalité | Priorité | Lot |
|---|---|---|---|
| F1 | Inscription avec informations personnelles **et** informations de l'entreprise (un seul formulaire) | Must | MVP |
| F2 | Confirmation du compte par e-mail, renvoi du lien | Must | MVP |
| F3 | Connexion / déconnexion (JWT + jeton de rafraîchissement) | Must | MVP |
| F4 | Mot de passe oublié / réinitialisation par e-mail | Should | MVP |
| F5 | Profil : consultation et modification des informations personnelles et de l'entreprise | Should | MVP |
| F6 | Projets : créer (nom, description), lister, renommer, supprimer | Must | MVP |
| F7 | Ajout du lien du dépôt dans un projet, avec détection automatique du fournisseur | Must | MVP |
| F8 | Détection public / privé ; demande d'un jeton d'accès uniquement pour un dépôt privé ; jeton chiffré et réutilisable pour le même hébergeur | Must | MVP |
| F9 | Adaptateurs GitHub, GitLab, Bitbucket Cloud | Must | MVP |
| F10 | Instances auto-hébergées GitLab et GitHub Enterprise Server | Must | MVP |
| F11 | Première analyse complète en arrière-plan avec progression | Must | MVP |
| F12 | Synchronisation automatique par webhooks (GitHub, GitLab, Bitbucket) | Must | MVP |
| F13 | Resynchronisation manuelle + resynchronisation planifiée (horaire sans webhook, nocturne pour tous) | Must | MVP |
| F14 | Liste des projets avec indicateurs clés et statut | Must | MVP |
| F15 | Tableau de bord du projet : 5 métriques DORA avec badge de fiabilité | Must | MVP |
| F16 | Tableau de bord du projet : KPI d'activité du MVP (section 10.2) | Must | MVP |
| F17 | Filtre temporel (7 j, 30 j, 90 j, tout, personnalisé) | Must | MVP |
| F18 | Historique des synchronisations | Should | MVP |
| F19 | Infobulles expliquant chaque formule | Should | MVP |
| F20 | Socle DevSecOps dans le pipeline : Dependabot, scan de secrets (Gitleaks), SAST (CodeQL), SonarQube Cloud, scan d'images (Trivy) | Must | MVP |
| F21 | Plusieurs dépôts dans un même projet (ex. frontend + backend), métriques agrégées | Could | Bonus |
| F22 | Connexion OAuth au fournisseur (au lieu de coller un jeton) | Could | Bonus |
| F23 | Azure DevOps, Bitbucket Data Center, Gitea / Forgejo | Could | Bonus |
| F24 | KPI avancés (langages, hotspots, propriété du code, workflows instables) | Could | Bonus |
| F25 | Comparaison de plusieurs projets sur une même période | Could | Bonus |
| F26 | Export PDF/CSV d'un tableau de bord | Could | Bonus |
| F27 | Notifications (e-mail) sur échec de synchronisation ou dégradation d'une métrique | Could | Bonus |
| F28 | Authentification à deux facteurs (2FA) | Could | Bonus |
| F29 | Mode sombre, internationalisation FR/EN | Could | Bonus |
| F30 | DevSecOps avancé : DAST (OWASP ZAP), SBOM, signature des images | Could | Bonus |

## 4.2 Hors périmètre (Won't)

- Comptes « entreprise » séparés, invitations et partage de projets entre utilisateurs (l'entreprise est une information du profil de l'utilisateur).
- Facturation et abonnements payants.
- Applications mobiles natives.
- Analyse sémantique du code source au-delà des métadonnées Git.
- Gestion d'incidents intégrée (les incidents sont déduits des données CI et des tickets).

## 4.3 Hypothèses et dépendances

| Hypothèse / dépendance | Impact |
|---|---|
| **[HYP]** Pour le MVP, un projet contient un seul dépôt ; le modèle de données permet déjà plusieurs dépôts (objectif bonus F21). | Réalisation plus rapide sans bloquer l'évolution. |
| **[HYP]** Un dépôt privé est lu grâce à un jeton d'accès fourni par l'utilisateur (PAT GitHub, PAT GitLab, *API token* ou *Repository Access Token* Bitbucket). OAuth est un objectif bonus. | L'utilisateur doit créer un jeton avec les droits de lecture (et webhooks pour le temps réel). |
| **[HYP]** Les dépôts publics GitHub sont lus avec un jeton technique de la plateforme (variable `GITHUB_TOKEN`) pour passer de 60 à 5 000 requêtes/heure. | Aucun jeton demandé à l'utilisateur pour un dépôt public. |
| L'installation automatique d'un webhook exige un jeton avec des droits d'administration sur le dépôt. | Pour un dépôt public sans jeton, ou un jeton en lecture seule, le projet fonctionne en mode « planifié » (resynchronisation horaire). L'utilisateur peut ajouter un jeton plus tard pour activer le temps réel. |
| Bitbucket Cloud a remplacé les *app passwords* par des *API tokens* (dépréciation 2025-2026) et permet de signer les webhooks avec un secret. | On utilise uniquement les API tokens et les jetons d'accès au dépôt. |
| Une instance auto-hébergée doit être joignable depuis le serveur de la plateforme (pas derrière un VPN d'entreprise). | Sinon le projet affiche « Instance injoignable ». |
| Les webhooks exigent une URL publique HTTPS. | En développement : tunnel (ngrok ou Cloudflare Tunnel). En production : serveur fourni par l'encadrant. |
| **[HYP]** Un service SMTP est disponible (fournisseur transactionnel ou Gmail en production, Mailpit en local). | Nécessaire pour la confirmation de compte et la réinitialisation du mot de passe. |
| Quotas API : GitHub 5 000 requêtes/heure par jeton, GitLab.com environ 2 000/minute par utilisateur, Bitbucket Cloud environ 1 000/heure par utilisateur sur les données de dépôt. | Synchronisation incrémentale et gestion des quotas obligatoires. |
| Les serveurs de déploiement seront fournis plus tard par l'encadrant. | Le déploiement continu (CD) est préparé puis activé à réception des serveurs. |
| L'encadrant a indiqué que Docker Compose n'est pas nécessaire. | Pas de fichier compose ; chaque service est lancé séparément (section 12). |

\newpage

# 5. Identification des acteurs

Il n'existe qu'**un seul type de compte** : l'utilisateur. Chaque utilisateur renseigne à la fois ses informations personnelles et celles de son entreprise ; l'entreprise est une information de son profil, pas un compte à part. Les projets d'un utilisateur ne sont visibles que par lui.

| Acteur | Type | Rôle |
|---|---|---|
| Visiteur | Humain | Consulte la page d'accueil, s'inscrit, confirme son e-mail. |
| Utilisateur | Humain | Se connecte, gère son profil, crée ses projets, colle les liens des dépôts, fournit un jeton pour les dépôts privés, consulte les tableaux de bord, relance une synchronisation. |
| API GitHub / GitLab / Bitbucket (cloud ou auto-hébergées) | Système externe | Fournissent les données des dépôts et envoient les webhooks. |
| Service e-mail (SMTP) | Système externe | Envoie les e-mails de confirmation et de réinitialisation. |
| Planificateur (Hangfire) | Système interne | Exécute les analyses en arrière-plan et les resynchronisations planifiées. |

**[HYP]** Un rôle « Administrateur de la plateforme » (supervision des comptes et des synchronisations) pourra être ajouté en objectif bonus ; il n'est pas nécessaire au MVP.

\newpage

# 6. Spécification des besoins fonctionnels

## 6.1 Inscription, confirmation et authentification

| ID | Exigence | Priorité |
|---|---|---|
| EF-01 | Le visiteur s'inscrit avec un formulaire unique en deux sections obligatoires. **Personnel** : prénom, nom, e-mail, mot de passe + confirmation, téléphone, poste. **Entreprise** : raison sociale, secteur, taille, pays, ville, adresse, site web (optionnel), identifiant légal (optionnel). | Must |
| EF-02 | Le système valide les champs côté client et côté serveur (format e-mail, téléphone, mot de passe ≥ 8 caractères avec majuscule, minuscule, chiffre, caractère spécial). | Must |
| EF-03 | L'e-mail est unique ; une tentative avec un e-mail existant renvoie un message neutre (pas de fuite d'information). | Must |
| EF-04 | Après inscription, le compte est créé à l'état « non confirmé » et un e-mail contenant un lien signé à durée limitée (24 h) est envoyé. | Must |
| EF-05 | Le clic sur le lien confirme le compte ; un lien expiré ou invalide affiche un message et propose le renvoi. | Must |
| EF-06 | Un compte non confirmé ne peut pas se connecter. | Must |
| EF-07 | L'utilisateur se connecte avec e-mail + mot de passe et reçoit un jeton d'accès JWT (15 min) et un jeton de rafraîchissement (7 jours, rotation). | Must |
| EF-08 | Après 5 échecs consécutifs, le compte est verrouillé 15 minutes. | Should |
| EF-09 | L'utilisateur peut se déconnecter (révocation du jeton de rafraîchissement). | Must |
| EF-10 | L'utilisateur peut demander la réinitialisation de son mot de passe par e-mail. | Should |
| EF-11 | L'utilisateur peut consulter et modifier ses informations personnelles et celles de son entreprise. | Should |
| EF-12 | L'utilisateur peut supprimer son compte, ce qui supprime ses projets, jetons et données collectées. | Should |

## 6.2 Projets

| ID | Exigence | Priorité |
|---|---|---|
| EF-13 | Après connexion, l'utilisateur arrive sur la liste de **ses** projets (nom, fournisseur détecté, état de l'analyse, dernière synchronisation, fréquence de déploiement, lead time). | Must |
| EF-14 | L'utilisateur crée un projet en lui donnant un nom (unique parmi ses projets) et une description optionnelle. | Must |
| EF-15 | L'utilisateur peut renommer, modifier la description ou supprimer un projet (suppression du webhook chez le fournisseur et des données en cascade). | Must |
| EF-16 | Un projet a un état : VIDE (aucun dépôt), EN_ANALYSE, PRÊT, ERREUR, ACCÈS_PERDU. | Must |
| EF-17 | Un utilisateur ne voit et ne modifie que ses propres projets. | Must |

## 6.3 Ajout du dépôt par son lien

| ID | Exigence | Priorité |
|---|---|---|
| EF-18 | Dans un projet, l'utilisateur colle le lien du dépôt. Formats acceptés : URL web (`https://hôte/chemin`), URL de clonage HTTPS (`.git`), URL SSH (`git@hôte:chemin.git`), URL pointant vers une branche ou un fichier (`/tree/...`, `/-/tree/...`, `/src/...`), avec ou sans `/` final. | Must |
| EF-19 | Le système normalise le lien et identifie le fournisseur : `github.com` → GitHub, `gitlab.com` → GitLab, `bitbucket.org` → Bitbucket Cloud ; tout autre hôte est sondé pour reconnaître une instance auto-hébergée (section 11.2). | Must |
| EF-20 | Le système interroge l'API sans jeton : si le dépôt répond, il est **public** et l'analyse démarre ; sinon il est considéré **privé (ou inexistant)** et un jeton d'accès est demandé, avec un guide indiquant comment le créer et quels droits cocher. | Must |
| EF-21 | Le jeton est vérifié auprès du fournisseur (identité, droits) puis stocké chiffré ; il n'est jamais renvoyé au navigateur. Il est rattaché à l'hébergeur et proposé automatiquement pour les prochains dépôts privés du même hébergeur. | Must |
| EF-22 | Si le dépôt reste inaccessible avec le jeton, le système affiche « Dépôt introuvable ou droits insuffisants » (HTTP 422). | Must |
| EF-23 | L'utilisateur peut, pour un dépôt public, fournir facultativement un jeton afin d'activer les mises à jour en temps réel (webhook). | Should |
| EF-24 | Le système refuse d'ajouter deux fois le même dépôt dans les projets d'un même utilisateur (HTTP 409). | Must |
| EF-25 | Le lien d'un projet peut être remplacé ; les anciennes données sont alors supprimées et une nouvelle analyse démarre. | Should |
| EF-26 | L'utilisateur peut gérer ses jetons enregistrés (liste par hébergeur, remplacement, suppression). | Should |

## 6.4 Analyse et synchronisation

| ID | Exigence | Priorité |
|---|---|---|
| EF-27 | L'ajout du lien déclenche une première analyse complète en arrière-plan (HTTP 202) avec affichage de la progression par ressource. | Must |
| EF-28 | Si le jeton le permet, le système installe un webhook avec un secret unique ; sinon le projet passe en mode « planifié » et l'utilisateur en est informé. | Must |
| EF-29 | Le point d'entrée webhook vérifie la signature (GitHub et Bitbucket : HMAC SHA-256 ; GitLab : jeton secret) et rejette toute requête non authentifiée. | Must |
| EF-30 | Le webhook répond en moins d'une seconde (HTTP 202) et place une synchronisation incrémentale en file. | Must |
| EF-31 | Les livraisons de webhook sont dédupliquées grâce à leur identifiant. | Must |
| EF-32 | L'utilisateur peut déclencher une resynchronisation manuelle. | Must |
| EF-33 | Les projets sans webhook sont resynchronisés toutes les heures ; tous les projets sont resynchronisés chaque nuit (filet de sécurité). | Must |
| EF-34 | La synchronisation est incrémentale et idempotente (aucun doublon). | Must |
| EF-35 | L'état d'un travail (PENDING, RUNNING, SUCCESS, PARTIAL, FAILED) est stocké et visible. | Must |
| EF-36 | Les erreurs (jeton révoqué, dépôt supprimé, quota atteint, instance injoignable, réseau) sont journalisées avec un message clair. | Must |

## 6.5 Tableau de bord du projet

| ID | Exigence | Priorité |
|---|---|---|
| EF-37 | Le tableau de bord affiche les 5 métriques DORA avec valeur, niveau de performance (Elite, High, Medium, Low) et badge de fiabilité. | Must |
| EF-38 | Le tableau de bord affiche les KPI d'activité du MVP (section 10.2) avec graphiques. | Must |
| EF-39 | Toutes les vues acceptent un filtre temporel. | Must |
| EF-40 | Une métrique non calculable affiche « N/A » avec le motif, jamais zéro. | Must |
| EF-41 | Chaque indicateur possède une infobulle expliquant sa formule et ses limites. | Should |
| EF-42 | Comparaison de plusieurs projets sur une même période. | Could |
| EF-43 | Export PDF/CSV. | Could |

\newpage

# 7. Exigences non fonctionnelles

| ID | Catégorie | Exigence |
|---|---|---|
| ENF-01 | Sécurité | Mots de passe hachés (ASP.NET Core Identity, PBKDF2-HMAC-SHA512, 100 000 itérations ou plus). |
| ENF-02 | Sécurité | Jetons des fournisseurs chiffrés au repos (ASP.NET Core Data Protection, AES-256) ; secrets de l'application dans des variables d'environnement ou des secrets GitHub, jamais dans le code. |
| ENF-03 | Contrôle d'accès | Chaque requête vérifie que le projet appartient à l'utilisateur connecté ; aucune donnée d'un autre utilisateur n'est jamais accessible. |
| ENF-04 | Performance | Le tableau de bord d'un projet de 10 000 commits s'affiche en moins de 2 secondes (requêtes indexées, agrégats SQL) ; la détection d'un lien répond en moins de 5 secondes. |
| ENF-05 | Réactivité | Webhook et déclenchement manuel répondent en moins d'une seconde ; tout le travail lourd est asynchrone. |
| ENF-06 | Idempotence | Rejouer une synchronisation ou un webhook ne crée aucun doublon. |
| ENF-07 | Résilience | Un échec sur une ressource secondaire n'annule pas les autres (statut PARTIAL) ; nouvelles tentatives automatiques avec délai croissant (Polly). |
| ENF-08 | Exactitude | Les indicateurs sont calculés de façon déterministe et vérifiés sur un jeu de données de référence. |
| ENF-09 | Transparence | Toute approximation est signalée par un badge. |
| ENF-10 | Maintenabilité | Architecture en couches (Clean Architecture : Domain, Application, Infrastructure, Api) ; aucune logique métier dans les contrôleurs. |
| ENF-11 | Extensibilité | Ajout d'un fournisseur par simple implémentation de `IGitProvider`. |
| ENF-12 | Qualité | Tests unitaires et d'intégration exécutés à chaque push ; couverture du moteur de métriques ≥ 80 %. |
| ENF-13 | Ergonomie | Interface responsive, états de chargement et d'erreur explicites, graphiques légendés. |
| ENF-14 | Observabilité | Journaux structurés (Serilog, JSON), identifiant de corrélation par requête, point de santé `/health`. |
| ENF-15 | Portabilité | Chaque service est livré sous forme d'image Docker indépendante (sans Docker Compose) ; l'application peut aussi être publiée sans Docker (`dotnet publish` + Nginx). |
| ENF-16 | Conformité | Données personnelles minimales ; adresses e-mail des auteurs de commits non stockées (seul le login est conservé) ; suppression du compte possible. |

\newpage

# 8. Règles de gestion

| ID | Règle |
|---|---|
| RG-01 | Il n'existe qu'un type de compte (Utilisateur). Les informations personnelles et les informations de l'entreprise sont toutes deux obligatoires à l'inscription (sauf site web et identifiant légal). |
| RG-02 | Un projet appartient à un et un seul utilisateur ; il n'est visible que par lui. |
| RG-03 | Le nom d'un projet est unique parmi les projets d'un même utilisateur. |
| RG-04 | Dans le MVP, un projet contient au plus un dépôt **[HYP]** ; le modèle autorise plusieurs dépôts pour l'objectif bonus F21. |
| RG-05 | Un même dépôt (hébergeur + identifiant externe) ne peut figurer qu'une fois dans les projets d'un même utilisateur. |
| RG-06 | Le fournisseur est déterminé par la plateforme à partir du lien ; l'utilisateur ne le choisit pas. |
| RG-07 | Un jeton n'est demandé que si le dépôt n'est pas accessible publiquement, ou si l'utilisateur veut activer le temps réel. |
| RG-08 | Un jeton est rattaché à un utilisateur et à un hébergeur (ex. `github.com`, `gitlab.entreprise.ma`) et peut servir à plusieurs projets. |
| RG-09 | Un compte non confirmé est supprimé automatiquement après 7 jours. |
| RG-10 | Un dépôt est identifié chez le fournisseur par son identifiant interne (et non son nom, qui peut changer). |
| RG-11 | Un commit est unique par (dépôt, sha) ; une PR/MR par (dépôt, numéro) ; un pipeline, un déploiement, une release, un ticket par (dépôt, identifiant externe). |
| RG-12 | Tous les horodatages sont stockés en UTC et affichés dans le fuseau du navigateur. |
| RG-13 | Les métriques DORA sont calculées sur la branche par défaut du dépôt. |
| RG-14 | Une médiane exige au moins 3 événements, un taux au moins 5 ; en dessous, statut INSUFFICIENT_DATA. |
| RG-15 | Une métrique non calculable est « N/A » et jamais 0. |
| RG-16 | Chaque métrique DORA affiche son badge (DIRECT, PROXY, INSUFFICIENT_DATA, UNAVAILABLE). |
| RG-17 | Les e-mails des auteurs de commits ne sont pas stockés ; seuls le login fournisseur et le nom affiché le sont. |
| RG-18 | Une livraison de webhook dont la signature est invalide est rejetée (HTTP 401) et journalisée. |
| RG-19 | Si un jeton est révoqué, les projets qui l'utilisent passent à l'état ACCÈS_PERDU et l'utilisateur est invité à fournir un nouveau jeton. |

\newpage

# 9. Conception UML

## 9.1 Diagramme de cas d'utilisation

```mermaid
flowchart LR
    V((Visiteur))
    U((Utilisateur))
    GH[[API GitHub / GitLab / Bitbucket]]
    SMTP[[Service e-mail]]

    subgraph SYS[FlowLens]
        UC1([S'inscrire avec infos personnelles et entreprise])
        UC2([Confirmer son e-mail])
        UC3([Se connecter])
        UC4([Gérer son profil])
        UC5([Consulter la liste de ses projets])
        UC6([Créer un projet])
        UC7([Ajouter le lien du dépôt])
        UC8([Fournir un jeton d'accès])
        UC9([Consulter le tableau de bord du projet])
        UC10([Resynchroniser])
        UC11([Recevoir un webhook])
        UC12([Détecter le fournisseur et la visibilité])
    end

    V --> UC1
    V --> UC2
    U --> UC3
    U --> UC4
    U --> UC5
    U --> UC6
    U --> UC7
    U --> UC9
    U --> UC10
    UC7 -.include.-> UC12
    UC12 -.extend si privé.-> UC8
    UC1 -.-> SMTP
    UC12 -.-> GH
    GH --> UC11
```

| ID | Cas d'utilisation | Acteurs | Exigences |
|---|---|---|---|
| CU-01 | S'inscrire | Visiteur, SMTP | EF-01 à EF-04 |
| CU-02 | Confirmer son e-mail | Visiteur | EF-05, EF-06 |
| CU-03 | Se connecter / se déconnecter | Utilisateur | EF-07 à EF-10 |
| CU-04 | Gérer son profil | Utilisateur | EF-11, EF-12 |
| CU-05 | Consulter la liste de ses projets | Utilisateur | EF-13, EF-17 |
| CU-06 | Créer / modifier / supprimer un projet | Utilisateur | EF-14 à EF-16 |
| CU-07 | Ajouter le lien du dépôt (inclut la détection) | Utilisateur, API | EF-18 à EF-25 |
| CU-08 | Fournir / gérer un jeton d'accès | Utilisateur, API | EF-20, EF-21, EF-23, EF-26 |
| CU-09 | Consulter le tableau de bord du projet | Utilisateur | EF-37 à EF-41 |
| CU-10 | Resynchroniser | Utilisateur | EF-32 |
| CU-11 | Recevoir un webhook | API fournisseur | EF-29 à EF-31 |

## 9.2 Diagramme de classes du domaine

```mermaid
classDiagram
    direction LR
    class User {
        Guid Id
        string FirstName
        string LastName
        string Email
        bool EmailConfirmed
        string PhoneNumber
        string JobTitle
        CompanyInfo Company
        DateTime CreatedAt
    }
    class CompanyInfo {
        <<value object>>
        string Name
        string Industry
        string Size
        string Country
        string City
        string Address
        string Website
        string LegalId
    }
    class Project {
        Guid Id
        string Name
        string Description
        ProjectStatus Status
        DateTime CreatedAt
    }
    class ProviderCredential {
        Guid Id
        ProviderType Provider
        string HostUrl
        string ExternalLogin
        string EncryptedToken
        CredentialStatus Status
    }
    class Repository {
        Guid Id
        ProviderType Provider
        string HostUrl
        bool IsSelfHosted
        string ExternalId
        string FullPath
        string WebUrl
        string DefaultBranch
        bool IsPrivate
        SyncMode SyncMode
        string WebhookSecretEnc
        DateTime LastSyncedAt
    }
    class SyncJob {
        Guid Id
        SyncTrigger Trigger
        SyncStatus Status
        DateTime StartedAt
        DateTime FinishedAt
        string Error
    }
    class Commit {
        string Sha
        string AuthorLogin
        DateTime AuthoredAt
        int Additions
        int Deletions
    }
    class PullRequest {
        int Number
        string Title
        string State
        DateTime CreatedAt
        DateTime FirstCommitAt
        DateTime FirstReviewAt
        DateTime MergedAt
    }
    class PipelineRun {
        string ExternalId
        string Name
        string Branch
        string Conclusion
        DateTime StartedAt
        DateTime FinishedAt
    }
    class Deployment {
        string ExternalId
        string Environment
        string Status
        DateTime CreatedAt
    }
    class Release {
        string TagName
        bool IsPrerelease
        DateTime PublishedAt
    }
    class Issue {
        int Number
        string State
        string[] Labels
        DateTime CreatedAt
        DateTime ClosedAt
    }
    User *-- CompanyInfo
    User "1" --> "*" Project : crée
    User "1" --> "*" ProviderCredential : enregistre
    Project "1" --> "0..*" Repository : contient (1 au MVP)
    ProviderCredential "0..1" --> "*" Repository : donne accès
    Repository "1" --> "*" SyncJob
    Repository "1" --> "*" Commit
    Repository "1" --> "*" PullRequest
    Repository "1" --> "*" PipelineRun
    Repository "1" --> "*" Deployment
    Repository "1" --> "*" Release
    Repository "1" --> "*" Issue
```

## 9.3 Séquence : inscription et confirmation par e-mail

```mermaid
sequenceDiagram
    actor V as Visiteur
    participant F as Frontend React
    participant API as API ASP.NET Core
    participant DB as PostgreSQL
    participant M as Service e-mail
    V->>F: Remplit le formulaire (section personnelle + section entreprise)
    F->>API: POST /api/v1/auth/register
    API->>API: Valide les deux sections (FluentValidation)
    API->>DB: Crée User + CompanyInfo (EmailConfirmed = false)
    API->>API: Génère un jeton de confirmation (24 h)
    API->>M: Envoie l'e-mail avec le lien
    API-->>F: 201 Created
    F-->>V: "Vérifiez votre boîte mail"
    V->>F: Clique sur le lien /confirm-email?userId&token
    F->>API: POST /api/v1/auth/confirm-email
    API->>DB: EmailConfirmed = true
    API-->>F: 200 OK
    F-->>V: "Compte activé, vous pouvez vous connecter"
```

## 9.4 Séquence : création d'un projet et analyse à partir du lien

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant F as Frontend
    participant API as API
    participant P as Fournisseur détecté
    participant Q as Hangfire
    participant DB as PostgreSQL
    U->>F: Nouveau projet (nom, description)
    F->>API: POST /api/v1/projects
    API->>DB: Project (VIDE)
    API-->>F: 201
    U->>F: Colle le lien du dépôt
    F->>API: POST /api/v1/projects/{id}/repository/detect {url}
    API->>API: Normalise le lien, identifie l'hôte
    API->>P: Sonde l'API sans jeton
    alt Dépôt public
        P-->>API: 200 métadonnées
        API-->>F: fournisseur, public, aucun jeton requis
    else Privé ou inexistant
        P-->>API: 401 / 403 / 404
        API-->>F: fournisseur, jeton requis (+ guide de création)
        U->>F: Colle son jeton
    end
    F->>API: POST /api/v1/projects/{id}/repository {url, token?}
    API->>P: GET dépôt (avec jeton si fourni)
    P-->>API: id, branche par défaut, visibilité
    API->>DB: Repository + ProviderCredential chiffré + SyncJob(PENDING), Project = EN_ANALYSE
    opt Jeton avec droits d'administration
        API->>P: Crée le webhook (URL publique + secret)
    end
    API->>Q: Enfile FullSync(repoId)
    API-->>F: 202 Accepted (jobId)
    Q->>P: Pagination commits, PR/MR, revues, pipelines, déploiements, releases, tickets
    Q->>DB: UPSERT des événements, Project = PRÊT
    F->>API: GET /api/v1/sync-jobs/{id} (toutes les 2 s)
    API-->>F: SUCCESS
    F-->>U: Affiche le tableau de bord du projet
```

## 9.5 Séquence : réception d'un webhook

```mermaid
sequenceDiagram
    participant P as GitHub / GitLab / Bitbucket
    participant API as API /api/v1/webhooks/{provider}/{repoId}
    participant DB as PostgreSQL
    participant Q as Hangfire
    P->>API: POST événement (push, PR/MR, pipeline...)
    API->>DB: Charge le dépôt et son secret
    API->>API: Vérifie la signature HMAC / le jeton
    alt Signature invalide
        API-->>P: 401 Unauthorized
    else Livraison déjà traitée
        API-->>P: 200 OK (ignorée)
    else Valide
        API->>DB: Enregistre WebhookDelivery
        API->>Q: Enfile IncrementalSync(repoId, type)
        API-->>P: 202 Accepted
    end
```

## 9.6 Diagramme d'états d'un travail de synchronisation

```mermaid
stateDiagram-v2
    [*] --> PENDING : création
    PENDING --> RUNNING : pris en charge par un worker
    RUNNING --> SUCCESS : toutes les ressources collectées
    RUNNING --> PARTIAL : quota atteint ou ressource secondaire en échec
    RUNNING --> FAILED : jeton révoqué, dépôt introuvable, instance injoignable, 3 échecs réseau
    PARTIAL --> PENDING : reprise après réinitialisation du quota
    FAILED --> PENDING : resynchronisation manuelle
    SUCCESS --> [*]
```

## 9.7 Diagramme d'activité : détection du lien

```mermaid
flowchart TD
    S([Lien collé]) --> N[Normaliser : https, retirer .git, /tree/..., convertir SSH]
    N --> H{Hôte ?}
    H -- github.com --> GH[GitHub]
    H -- gitlab.com --> GL[GitLab]
    H -- bitbucket.org --> BB[Bitbucket Cloud]
    H -- autre --> PR[Sonder l'instance]
    PR --> P1{GET /api/v4/version ou /api/v4/projects/chemin répond comme GitLab ?}
    P1 -- Oui --> GLS[GitLab auto-hébergé]
    P1 -- Non --> P2{GET /api/v3/meta répond ?}
    P2 -- Oui --> GHE[GitHub Enterprise Server]
    P2 -- Non --> P3{Gitea, Bitbucket Data Center, Azure DevOps ?}
    P3 -- Oui --> NS[Reconnu, pas encore pris en charge]
    P3 -- Non --> KO[Lien non reconnu]
    GH --> A{L'API répond sans jeton ?}
    GL --> A
    BB --> A
    GLS --> A
    GHE --> A
    A -- Oui --> PUB[Public : analyser]
    A -- Non --> TOK[Privé : demander un jeton]
    TOK --> B{Accès avec le jeton ?}
    B -- Oui --> PRIV[Privé : analyser]
    B -- Non --> ERR[Introuvable ou droits insuffisants]
```

## 9.8 Diagramme d'activité : synchronisation incrémentale

```mermaid
flowchart TD
    S([Début]) --> A[Charger dépôt + jeton déchiffré]
    A --> B{Dépôt accessible ?}
    B -- Non --> F1[Statut FAILED, projet = ACCÈS_PERDU] --> E([Fin])
    B -- Oui --> C[Lire le curseur de dernière synchronisation]
    C --> D[Pour chaque ressource : commits, PR/MR, revues, pipelines, déploiements, releases, tickets, branches]
    D --> G[Appeler l'API page par page depuis le curseur]
    G --> H{Quota restant suffisant ?}
    H -- Non --> P1[Statut PARTIAL + reprise planifiée à l'heure de réinitialisation] --> E
    H -- Oui --> I[Normaliser en UTC, retirer les e-mails, UPSERT]
    I --> J{Autre page ?}
    J -- Oui --> G
    J -- Non --> K{Autre ressource ?}
    K -- Oui --> D
    K -- Non --> L[Mettre à jour le curseur et LastSyncedAt]
    L --> M[Invalider le cache des métriques]
    M --> N[Statut SUCCESS, projet = PRÊT] --> E
```

\newpage

# 10. Spécification des indicateurs

## 10.1 Règles générales

- **Fenêtre temporelle** : tout indicateur est calculé sur [début, fin] ; « tout » commence au premier commit.
- **Médiane** plutôt que moyenne pour les durées (résistance aux valeurs extrêmes) ; le 90e centile est affiché en complément.
- **Branche de référence** : branche par défaut pour les métriques DORA.
- **Semaine** = 7 jours ; nombre de semaines = durée en jours / 7.
- **Calcul à la demande** à partir des événements stockés, avec cache court (5 minutes) invalidé à chaque synchronisation.

## 10.2 Niveau 1 : KPI d'activité

| Catégorie | Indicateur | Définition | Source | Lot |
|---|---|---|---|---|
| Commits | Nombre de commits | Total sur la période (toutes branches). | Commits | MVP |
| Commits | Commits par semaine / par jour | Série temporelle. | Commits | MVP |
| Commits | Carte de chaleur jour × heure | Répartition des commits par jour de semaine et heure. | Commits | MVP |
| Commits | Taille moyenne d'un commit | Moyenne de (ajouts + suppressions). | Commits | MVP |
| Commits | Code churn | Lignes ajoutées et supprimées par semaine. | Commits | MVP |
| Contributeurs | Contributeurs actifs | Auteurs distincts sur la période. | Commits | MVP |
| Contributeurs | Commits par contributeur | Répartition par auteur. | Commits | MVP |
| Contributeurs | Équilibre des contributions | Part (%) du contributeur le plus actif. | Commits | MVP |
| Contributeurs | Bus factor | Nombre minimal d'auteurs cumulant 50 % des commits. | Commits | MVP |
| Contributeurs | Jours actifs | Jours distincts avec au moins un commit. | Commits | MVP |
| PR / MR | PR/MR ouvertes, fusionnées, fermées sans fusion | Comptages sur la période. | Pull/Merge Requests | MVP |
| PR / MR | Temps de cycle | Médiane (fusion − création). | PR/MR | MVP |
| PR / MR | Temps avant première revue | Médiane (première revue − création). | PR/MR + revues | MVP |
| PR / MR | Temps de revue à fusion | Médiane (fusion − première revue). | PR/MR + revues | MVP |
| PR / MR | Taille des PR/MR | Médiane des lignes modifiées ; répartition S/M/L/XL. | PR/MR | MVP |
| PR / MR | Taux de PR/MR fusionnées sans revue | PR fusionnées sans aucune approbation / total fusionnées. | PR/MR + revues | MVP |
| PR / MR | Commentaires par PR/MR | Moyenne des commentaires de revue. | Revues | Bonus |
| Branches | Nombre de branches, branches inactives (> 30 j) | Au dernier passage. | Branches | MVP |
| CI | Taux de succès des pipelines | Succès / (succès + échecs). | Pipelines | MVP |
| CI | Durée médiane d'un pipeline | Médiane (fin − début). | Pipelines | MVP |
| CI | Pipelines par semaine | Série temporelle. | Pipelines | MVP |
| CI | Workflows les plus instables | Classement par taux d'échec. | Pipelines | Bonus |
| Tickets | Tickets ouverts / fermés | Comptages sur la période. | Issues | MVP |
| Tickets | Délai de résolution | Médiane (fermeture − création). | Issues | MVP |
| Tickets | Bugs ouverts | Tickets portant un label « bug ». | Issues | MVP |
| Releases | Nombre de releases, intervalle moyen | Comptage et médiane des intervalles. | Releases / Tags | MVP |
| Code | Langages | Répartition en octets. | API langages | Bonus |
| Code | Hotspots | Fichiers les plus souvent modifiés. | Fichiers des commits | Bonus |
| Code | Propriété du code | Contributeur principal par dossier. | Fichiers des commits | Bonus |

## 10.3 Niveau 2 : métriques DORA

| Métrique | Source prioritaire (DIRECT) | Approximation (PROXY) | Formule |
|---|---|---|---|
| Deployment Frequency (DF) | Déploiements réussis vers un environnement « production » / « prod » (API Deployments GitHub, Environments GitLab). | Releases publiées, puis pipelines réussis nommés « deploy » ou « release » sur la branche par défaut. | DF = N_déploiements / semaines |
| Change Lead Time (CLT) | Pour chaque déploiement, médiane (date de déploiement − date du commit) des commits qu'il contient. | Médiane (fusion − premier commit) des PR/MR fusionnées sur la branche par défaut. | médiane(...) en heures |
| Change Failure Rate (CFR) | Déploiements suivis d'un incident (ticket « incident »/« bug » lié, ou déploiement en échec). | Pipelines en échec sur la branche par défaut / total. | CFR = N_échecs / N_total × 100 |
| Failed Deployment Recovery Time (FDRT) | Médiane (déploiement réussi suivant − déploiement en échec). | Médiane (prochain pipeline réussi − pipeline en échec) d'un même workflow sur la branche par défaut. | médiane(...) en heures |
| Deployment Rework Rate (DRR) | Déploiements non planifiés (hotfix) / total des déploiements. | PR/MR fusionnées dont le titre ou la branche contient « revert », « hotfix » ou « fix! » / total fusionnées. | DRR = N_reprises / N_total × 100 |

## 10.4 Niveaux de performance (repères DORA)

| Métrique | Elite | High | Medium | Low |
|---|---|---|---|---|
| Deployment Frequency | Plusieurs fois par jour | Entre 1/jour et 1/semaine | Entre 1/semaine et 1/mois | Moins d'une fois par mois |
| Change Lead Time | Moins d'un jour | 1 jour à 1 semaine | 1 semaine à 1 mois | Plus d'un mois |
| Change Failure Rate | 0 à 5 % | 5 à 10 % | 10 à 15 % | Plus de 15 % |
| Recovery Time | Moins d'une heure | Moins d'un jour | 1 jour à 1 semaine | Plus d'une semaine |

**[HYP]** Ces seuils reprennent les repères historiques des rapports DORA ; ils sont paramétrables dans la configuration.

## 10.5 Étiquettes de fiabilité

| Étiquette | Signification | Rendu |
|---|---|---|
| DIRECT | Calcul à partir de déploiements explicites. | Valeur + badge vert |
| PROXY | Calcul à partir d'une approximation documentée. | Valeur + badge bleu |
| INSUFFICIENT_DATA | Des événements existent mais sous le seuil (RG-14). | « Données insuffisantes » + compteur |
| UNAVAILABLE | Aucun artefact exploitable. | « N/A » + motif |

## 10.6 Usage responsable

Les indicateurs décrivent une dynamique technique, pas la valeur d'une personne. L'interface ne propose ni classement individuel ni score global unique, et rappelle le contexte de chaque chiffre.

\newpage

# 11. Collecte des données multi-fournisseurs

## 11.1 Abstraction des fournisseurs

Chaque fournisseur implémente l'interface `IGitProvider` : `ProbeAsync(host)`, `GetRepositoryAsync`, `ValidateTokenAsync`, `GetCommitsAsync(since)`, `GetPullRequestsAsync(since)`, `GetReviewsAsync`, `GetPipelineRunsAsync(since)`, `GetDeploymentsAsync`, `GetReleasesAsync`, `GetIssuesAsync(since)`, `GetBranchesAsync`, `CreateWebhookAsync`, `DeleteWebhookAsync`, `VerifyWebhook(request)`. Les données sont converties en un modèle commun (Commit, PullRequest, PipelineRun…). Les adaptateurs GitHub et GitLab acceptent une **adresse de base** : `https://api.github.com` ou `https://<hôte>/api/v3` (GitHub Enterprise Server), `https://gitlab.com/api/v4` ou `https://<hôte>/api/v4` (GitLab auto-hébergé).

## 11.2 Détection du fournisseur à partir du lien

| Étape | Règle |
|---|---|
| 1. Normalisation | Accepter `https://`, `http://`, `git@hôte:chemin.git`, `ssh://git@hôte/chemin`. Retirer `.git`, le `/` final et les suffixes de navigation (`/tree/…`, `/blob/…`, `/-/tree/…`, `/src/…`, `/pulls`, `/issues`…). |
| 2. Hôtes connus | `github.com` → GitHub ; `gitlab.com` → GitLab ; `bitbucket.org` → Bitbucket Cloud ; `dev.azure.com`, `*.visualstudio.com` → Azure DevOps (bonus). |
| 3. Sondage d'un hôte inconnu | `GET https://hôte/api/v4/version` ou `/api/v4/projects/<chemin encodé>` (réponse JSON au format GitLab) → GitLab auto-hébergé. `GET https://hôte/api/v3/meta` → GitHub Enterprise Server. `GET /api/v1/version` → Gitea/Forgejo (bonus). `GET /rest/api/1.0/application-properties` → Bitbucket Data Center (bonus). Délai maximal 5 s par sonde. |
| 4. Visibilité | Appel du dépôt **sans jeton** : 200 = public ; 401/403/404 = privé ou inexistant → demande de jeton. |
| 5. Vérification finale | Appel avec le jeton : 200 = accès accordé ; sinon HTTP 422 « introuvable ou droits insuffisants ». |

Le résultat de la détection est mis en cache par hôte (24 h) pour éviter de sonder à chaque ajout.

## 11.3 Correspondance des ressources

| Donnée | GitHub (REST v3) | GitLab (REST v4) | Bitbucket Cloud (REST 2.0) |
|---|---|---|---|
| Dépôt | `GET /repos/{o}/{r}` | `GET /projects/{id}` | `GET /repositories/{ws}/{slug}` |
| Commits | `GET /repos/{o}/{r}/commits?since=` | `GET /projects/{id}/repository/commits?since=&with_stats=true` | `GET /repositories/{ws}/{slug}/commits` (pagination jusqu'au dernier sha connu) + `/diffstat/{sha}` |
| PR / MR | `GET /repos/{o}/{r}/pulls?state=all` | `GET /projects/{id}/merge_requests?updated_after=` | `GET /repositories/{ws}/{slug}/pullrequests?state=OPEN&state=MERGED&state=DECLINED` |
| Revues | `GET /repos/{o}/{r}/pulls/{n}/reviews` | `GET /projects/{id}/merge_requests/{iid}/approvals` et `/notes` | `GET .../pullrequests/{id}/activity` (approbations, commentaires) |
| Pipelines | `GET /repos/{o}/{r}/actions/runs` | `GET /projects/{id}/pipelines?updated_after=` | `GET /repositories/{ws}/{slug}/pipelines/` |
| Déploiements | `GET /repos/{o}/{r}/deployments` + `/statuses` | `GET /projects/{id}/deployments` | `GET /repositories/{ws}/{slug}/deployments/` + environnements |
| Releases | `GET /repos/{o}/{r}/releases` | `GET /projects/{id}/releases` | Pas de releases : tags `GET .../refs/tags` |
| Tickets | `GET /repos/{o}/{r}/issues?since=` (hors PR) | `GET /projects/{id}/issues?updated_after=` | `GET .../issues` (si le suivi de tickets est activé ; souvent remplacé par Jira → N/A) |
| Branches | `GET /repos/{o}/{r}/branches` | `GET /projects/{id}/repository/branches` | `GET .../refs/branches` |
| Webhook | `POST /repos/{o}/{r}/hooks` | `POST /projects/{id}/hooks` | `POST /repositories/{ws}/{slug}/hooks` |

## 11.4 Webhooks

| Fournisseur | Événements abonnés | Vérification |
|---|---|---|
| GitHub / GitHub Enterprise Server | `push`, `pull_request`, `pull_request_review`, `workflow_run`, `deployment_status`, `release`, `issues` | En-tête `X-Hub-Signature-256` = HMAC-SHA256(secret, corps), comparaison en temps constant. |
| GitLab / GitLab auto-hébergé | Push, Merge request, Pipeline, Deployment, Release, Issues | En-tête `X-Gitlab-Token` égal au secret du dépôt. |
| Bitbucket Cloud | `repo:push`, `pullrequest:created/updated/fulfilled/rejected/approved`, `repo:commit_status_created/updated`, `issue:created/updated` | Secret du webhook : en-tête `X-Hub-Signature` = HMAC-SHA256 du corps ; identifiant de livraison `X-Request-UUID`. |

**Complexité :** les webhooks sont d'une difficulté modérée. Le code du point d'entrée est court (vérifier la signature puis enfiler un travail). Les deux contraintes réelles sont : (1) l'application doit être joignable depuis Internet en HTTPS, ce qui se règle en développement avec un tunnel (ngrok) et en production avec le serveur ; (2) il faut un jeton avec droits d'administration pour créer le webhook, d'où le mode planifié de secours.

**Principe retenu :** le webhook sert de **déclencheur** d'une synchronisation incrémentale. Le même code de collecte sert aux webhooks, à la resynchronisation manuelle et aux tâches planifiées.

## 11.5 Gestion des quotas et erreurs

- Lecture des en-têtes de quota : `X-RateLimit-Remaining` / `X-RateLimit-Reset` (GitHub), `RateLimit-Remaining` / `RateLimit-Reset` (GitLab), `X-RateLimit-Remaining` et réponses 429 (Bitbucket).
- Sous un seuil de 50 requêtes restantes, ou sur un 429, la tâche s'arrête en PARTIAL et se replanifie à l'heure de réinitialisation.
- Erreurs 5xx et réseau : 3 nouvelles tentatives avec attente exponentielle (Polly), puis FAILED.
- Erreurs 401 : le jeton passe en « invalide », le projet en ACCÈS_PERDU.
- Instance auto-hébergée injoignable (délai dépassé, DNS, certificat) : FAILED avec message « Instance injoignable ».

\newpage

# 12. Architecture technique et déploiement

## 12.1 Vue d'ensemble

```mermaid
flowchart LR
    subgraph Client
        B[Navigateur]
    end
    subgraph Serveur
        N[Nginx<br/>HTTPS, fichiers React]
        API[API ASP.NET Core<br/>REST + Webhooks]
        W[Workers Hangfire<br/>synchronisation]
        DB[(PostgreSQL)]
    end
    subgraph Externes
        GH[API GitHub / GHES]
        GL[API GitLab cloud ou auto-hébergé]
        BB[API Bitbucket Cloud]
        SMTP[Serveur SMTP]
    end
    B -->|HTTPS| N
    N -->|/api| API
    API --> DB
    W --> DB
    API -->|file de travaux| W
    W --> GH
    W --> GL
    W --> BB
    API --> GH
    API --> GL
    API --> BB
    GH -->|webhooks| N
    GL -->|webhooks| N
    BB -->|webhooks| N
    API --> SMTP
```

**[HYP]** Les workers Hangfire tournent dans le même processus que l'API pour le MVP (monolithe modulaire) ; ils pourront être séparés plus tard sans changer le code.

## 12.2 Choix technologiques

| Couche | Technologies | Justification |
|---|---|---|
| Frontend | React 18, TypeScript, Vite, React Router, TanStack Query, React Hook Form + Zod, Recharts, Tailwind CSS + shadcn/ui | Écosystème standard, typage, formulaires validés, graphiques. |
| Backend | .NET 10 (LTS), ASP.NET Core Web API, C# | Pile demandée, performante, support long terme jusqu'en 2028. |
| Accès aux données | Entity Framework Core 10 + Npgsql, migrations EF | ORM officiel, migrations versionnées. |
| Authentification | ASP.NET Core Identity, JWT Bearer, jetons de rafraîchissement | Gestion native des utilisateurs, confirmation d'e-mail, verrouillage. |
| Tâches de fond | Hangfire (stockage PostgreSQL) | Files, reprises automatiques, tâches planifiées, tableau de bord. |
| Appels HTTP | `HttpClientFactory` + Polly ; Octokit (GitHub) en option | Résilience, gestion des quotas. |
| Validation | FluentValidation | Règles lisibles et testables. |
| E-mail | MailKit (SMTP) ; Mailpit en local | Standard .NET, test local sans envoi réel. |
| Journalisation | Serilog (console JSON, fichier) | Journaux structurés. |
| Base de données | PostgreSQL 16 | Fonctions `percentile_cont` pour les médianes, JSONB. |
| Tests | xUnit, FluentAssertions, NSubstitute, WireMock.Net, Testcontainers ; Vitest + Testing Library ; Playwright (bout en bout, bonus) | Tests isolés sans dépendance réseau. |
| CI/CD | GitHub Actions, GitHub Container Registry (GHCR) | Intégré au dépôt, gratuit, sans serveur CI à maintenir. |
| Documentation API | OpenAPI (Swagger / Scalar) | Contrat d'API à jour automatiquement. |

## 12.3 Organisation de la solution .NET

| Projet | Contenu |
|---|---|
| `FlowLens.Domain` | Entités, énumérations, règles métier pures. |
| `FlowLens.Application` | Cas d'utilisation, interfaces (`IGitProvider`, `IEmailSender`), DTO, moteur de métriques. |
| `FlowLens.Infrastructure` | EF Core, détecteur de lien, adaptateurs GitHub/GitLab/Bitbucket, e-mail, chiffrement, Hangfire. |
| `FlowLens.Api` | Contrôleurs, authentification, webhooks, configuration. |
| `FlowLens.UnitTests`, `FlowLens.IntegrationTests` | Tests. |

## 12.4 Déploiement (sans Docker Compose)

```mermaid
flowchart TB
    subgraph GitHub
        R[Dépôt du projet] --> GA[GitHub Actions]
        GA --> REG[(GHCR<br/>images Docker)]
    end
    subgraph Serveur fourni par l'encadrant
        NG[Nginx + certificat TLS]
        C1[Conteneur flowlens-api]
        C2[Conteneur flowlens-web]
        PG[(PostgreSQL<br/>service système ou conteneur)]
    end
    GA -->|SSH : docker pull + docker run| C1
    GA -->|SSH : docker pull + docker run| C2
    REG -.-> C1
    REG -.-> C2
    NG --> C2
    NG --> C1
    C1 --> PG
```

Deux variantes sont prévues, selon ce que permettront les serveurs :

1. **Avec Docker (sans Compose)** : chaque service a son `Dockerfile`. Le pipeline publie les images dans GHCR puis, via SSH, exécute `docker pull` et `docker run` pour chaque conteneur. Un script `deploy.sh` versionné dans le dépôt remplace Docker Compose.
2. **Sans Docker** : `dotnet publish` produit un exécutable, copié sur le serveur et lancé comme service `systemd` ; le build React est servi par Nginx.

| Environnement | Rôle | Déclenchement |
|---|---|---|
| Local | Développement | Manuel (`dotnet run`, `npm run dev`, PostgreSQL local) |
| Staging **[HYP]** | Recette avant production | Automatique à chaque fusion sur `main` |
| Production | Démonstration finale | Sur publication d'un tag `v*` avec approbation manuelle |

\newpage

# 13. Modèle de données

```mermaid
erDiagram
    USERS ||--o{ PROJECTS : cree
    USERS ||--o{ PROVIDER_CREDENTIALS : enregistre
    USERS ||--o{ REFRESH_TOKENS : detient
    PROJECTS ||--o{ REPOSITORIES : contient
    PROVIDER_CREDENTIALS |o--o{ REPOSITORIES : accede
    REPOSITORIES ||--o{ SYNC_JOBS : historise
    REPOSITORIES ||--o{ WEBHOOK_DELIVERIES : recoit
    REPOSITORIES ||--o{ COMMITS : contient
    REPOSITORIES ||--o{ PULL_REQUESTS : contient
    PULL_REQUESTS ||--o{ REVIEWS : recoit
    REPOSITORIES ||--o{ PIPELINE_RUNS : contient
    REPOSITORIES ||--o{ DEPLOYMENTS : contient
    REPOSITORIES ||--o{ RELEASES : contient
    REPOSITORIES ||--o{ ISSUES : contient
    REPOSITORIES ||--o{ BRANCHES : contient
    USERS {
        uuid id PK
        text email UK
        bool email_confirmed
        text password_hash
        text first_name
        text last_name
        text phone
        text job_title
        text company_name
        text company_industry
        text company_size
        text company_country
        text company_city
        text company_address
        text company_website
        text company_legal_id
        timestamptz created_at
    }
    PROJECTS {
        uuid id PK
        uuid user_id FK
        text name
        text description
        text status
        timestamptz created_at
    }
    PROVIDER_CREDENTIALS {
        uuid id PK
        uuid user_id FK
        text provider
        text host_url
        text external_login
        text encrypted_token
        text status
    }
    REFRESH_TOKENS {
        uuid id PK
        uuid user_id FK
        text token_hash
        timestamptz expires_at
        timestamptz revoked_at
    }
    REPOSITORIES {
        uuid id PK
        uuid project_id FK
        uuid credential_id FK
        text provider
        text host_url
        bool is_self_hosted
        text external_id
        text full_path
        text web_url
        text default_branch
        bool is_private
        text sync_mode
        text webhook_id
        text webhook_secret_enc
        timestamptz last_synced_at
    }
    SYNC_JOBS {
        uuid id PK
        uuid repository_id FK
        text trigger
        text status
        timestamptz started_at
        timestamptz finished_at
        text error
        jsonb stats
    }
    WEBHOOK_DELIVERIES {
        uuid id PK
        uuid repository_id FK
        text delivery_id UK
        text event_type
        timestamptz received_at
    }
    COMMITS {
        bigint id PK
        uuid repository_id FK
        text sha
        text author_login
        text author_name
        timestamptz authored_at
        int additions
        int deletions
        bool on_default_branch
    }
    PULL_REQUESTS {
        bigint id PK
        uuid repository_id FK
        int number
        text title
        text state
        text source_branch
        text target_branch
        text author_login
        int additions
        int deletions
        timestamptz created_at
        timestamptz first_commit_at
        timestamptz first_review_at
        timestamptz merged_at
        timestamptz closed_at
    }
    REVIEWS {
        bigint id PK
        bigint pull_request_id FK
        text reviewer_login
        text state
        timestamptz submitted_at
    }
    PIPELINE_RUNS {
        bigint id PK
        uuid repository_id FK
        text external_id
        text name
        text branch
        text conclusion
        timestamptz started_at
        timestamptz finished_at
    }
    DEPLOYMENTS {
        bigint id PK
        uuid repository_id FK
        text external_id
        text environment
        text status
        text sha
        timestamptz created_at
    }
    RELEASES {
        bigint id PK
        uuid repository_id FK
        text tag_name
        bool is_prerelease
        timestamptz published_at
    }
    ISSUES {
        bigint id PK
        uuid repository_id FK
        int number
        text state
        text labels
        timestamptz created_at
        timestamptz closed_at
    }
    BRANCHES {
        bigint id PK
        uuid repository_id FK
        text name
        timestamptz last_commit_at
    }
```

Les informations de l'entreprise sont stockées dans la table `users` (objet valeur `CompanyInfo` mappé par EF Core en *owned type*), car l'entreprise n'est pas un compte à part.

Contraintes d'unicité principales : `users(email)`, `projects(user_id, name)`, `provider_credentials(user_id, host_url)`, `repositories(project_id, host_url, external_id)` et vérification applicative RG-05 au niveau de l'utilisateur, `commits(repository_id, sha)`, `pull_requests(repository_id, number)`, `pipeline_runs(repository_id, external_id)`, `deployments(repository_id, external_id)`, `releases(repository_id, tag_name)`, `issues(repository_id, number)`, `webhook_deliveries(delivery_id)`. Index sur toutes les colonnes de date utilisées par les filtres.

Exemple de requête (Change Lead Time proxy médian d'un projet) :

```sql
SELECT percentile_cont(0.5) WITHIN GROUP (
         ORDER BY EXTRACT(EPOCH FROM (pr.merged_at - pr.first_commit_at)) / 3600
       ) AS median_hours,
       COUNT(*) AS events
FROM pull_requests pr
JOIN repositories r ON r.id = pr.repository_id
WHERE r.project_id = @projectId
  AND pr.merged_at BETWEEN @from AND @to
  AND pr.target_branch = r.default_branch;
```

\newpage

# 14. Spécification de l'API REST

Préfixe `/api/v1`, format JSON, erreurs au format *Problem Details* (RFC 9457). Toutes les routes sauf celles marquées « Public » exigent `Authorization: Bearer <JWT>`. Toute route `/projects/{id}` vérifie que le projet appartient à l'utilisateur connecté (sinon 404, pour ne pas révéler son existence).

| Méthode | Route | Description | Accès |
|---|---|---|---|
| POST | `/auth/register` | Inscription (personnel + entreprise) | Public |
| POST | `/auth/confirm-email` | Confirmation du compte | Public |
| POST | `/auth/resend-confirmation` | Renvoi du lien | Public |
| POST | `/auth/login` | Connexion, renvoie JWT + refresh | Public |
| POST | `/auth/refresh` | Rotation du jeton | Public (refresh valide) |
| POST | `/auth/logout` | Révocation | Connecté |
| POST | `/auth/forgot-password`, `/auth/reset-password` | Réinitialisation | Public |
| GET / PUT / DELETE | `/me` | Profil (personnel + entreprise), suppression du compte | Connecté |
| GET | `/projects` | Liste de mes projets avec indicateurs clés | Connecté |
| POST | `/projects` | Créer un projet | Connecté |
| GET / PATCH / DELETE | `/projects/{id}` | Détail, renommer, supprimer | Propriétaire |
| POST | `/projects/{id}/repository/detect` | Analyse le lien : fournisseur, auto-hébergé, public/privé, jeton requis | Propriétaire |
| POST | `/projects/{id}/repository` | Ajoute le lien (+ jeton éventuel), lance l'analyse (202) | Propriétaire |
| PUT | `/projects/{id}/repository` | Remplace le lien | Propriétaire |
| POST | `/projects/{id}/repository/webhook` | (Ré)installe le webhook | Propriétaire |
| POST | `/projects/{id}/sync` | Resynchroniser (202) | Propriétaire |
| GET | `/projects/{id}/sync-jobs` | Historique | Propriétaire |
| GET | `/sync-jobs/{id}` | État et progression d'un travail | Propriétaire |
| GET | `/projects/{id}/metrics/dora?from&to` | Métriques DORA | Propriétaire |
| GET | `/projects/{id}/metrics/activity?from&to` | KPI d'activité | Propriétaire |
| GET | `/projects/{id}/metrics/timeseries?metric&from&to&interval` | Séries pour les graphiques | Propriétaire |
| GET | `/credentials` | Mes jetons enregistrés (hébergeur, login, état ; jamais le jeton) | Connecté |
| PUT / DELETE | `/credentials/{id}` | Remplacer / supprimer un jeton | Propriétaire |
| POST | `/webhooks/github/{repoId}`, `/webhooks/gitlab/{repoId}`, `/webhooks/bitbucket/{repoId}` | Réception des webhooks | Public (signature obligatoire) |
| GET | `/health` | État de santé | Public |

Exemple de réponse de `/projects/{id}/repository/detect` :

```json
{
  "normalizedUrl": "https://gitlab.entreprise.ma/equipe/backend",
  "provider": "GITLAB",
  "isSelfHosted": true,
  "hostUrl": "https://gitlab.entreprise.ma",
  "fullPath": "equipe/backend",
  "visibility": "PRIVATE_OR_NOT_FOUND",
  "tokenRequired": true,
  "savedCredentialAvailable": false,
  "tokenHelpUrl": "https://gitlab.entreprise.ma/-/user_settings/personal_access_tokens",
  "requiredScopes": ["read_api", "api (pour le temps réel)"]
}
```

| Code | Cas |
|---|---|
| 200 / 201 / 202 / 204 | Succès, création, traitement asynchrone accepté, suppression. |
| 400 | Données invalides, lien mal formé. |
| 401 | Non authentifié, jeton expiré, signature de webhook invalide. |
| 404 | Ressource introuvable ou n'appartenant pas à l'utilisateur. |
| 409 | Doublon (e-mail, nom de projet, dépôt déjà ajouté). |
| 422 | Fournisseur non reconnu ou non pris en charge, dépôt inaccessible avec le jeton fourni. |
| 429 | Trop de requêtes (limitation de débit). |
| 502 / 504 | Erreur ou délai dépassé chez le fournisseur Git / instance injoignable. |

\newpage

# 15. Sécurité et confidentialité

| Domaine | Mesures |
|---|---|
| Authentification | Identity (hachage PBKDF2), confirmation d'e-mail obligatoire, verrouillage après 5 échecs, JWT courts signés (HS256, clé ≥ 256 bits) + refresh tokens hachés en base avec rotation. |
| Autorisation | Politique ASP.NET Core `ProjectOwner` ; chaque requête filtre par l'identifiant de l'utilisateur connecté. |
| Jetons fournisseurs | Chiffrés (Data Protection), jamais renvoyés au client ni journalisés ; droits minimaux recommandés (lecture + webhooks). |
| Webhooks | Secret unique par dépôt, signature vérifiée en temps constant, déduplication. |
| Détection de lien (SSRF) | Les sondes vers des hôtes inconnus n'acceptent que HTTPS sur le port 443, refusent les adresses IP privées, locales et de métadonnées cloud (127.0.0.0/8, 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16, 169.254.0.0/16), limitent le délai à 5 s et ne suivent pas les redirections vers ces adresses. |
| Entrées | Validation FluentValidation, requêtes paramétrées EF Core. |
| Transport | HTTPS obligatoire (HSTS), CORS limité au domaine du frontend. |
| En-têtes | CSP, X-Content-Type-Options, X-Frame-Options, Referrer-Policy. |
| Limitation de débit | Middleware de rate limiting sur `/auth/*` et `/webhooks/*`. |
| Secrets | Variables d'environnement, *User Secrets* en local, *GitHub Secrets* dans le pipeline. |
| Données personnelles | Minimisation (RG-17), suppression du compte et des données associées (EF-12). |

# 16. Gestion des erreurs et journalisation

| Scénario | Comportement |
|---|---|
| Jeton fournisseur révoqué | Travail FAILED, projet ACCÈS_PERDU, bannière invitant à fournir un nouveau jeton. |
| Lien non reconnu | Message « Fournisseur non reconnu » avec la liste des fournisseurs pris en charge. |
| Instance auto-hébergée injoignable | FAILED « Instance injoignable » (DNS, délai, certificat) ; nouvelle tentative à la prochaine synchronisation planifiée. |
| Dépôt supprimé ou renommé | Recherche par identifiant externe ; s'il n'existe plus : FAILED « Dépôt introuvable », données historiques conservées. |
| Quota atteint | PARTIAL, reprise automatique à l'heure de réinitialisation. |
| Erreur réseau / 5xx | 3 tentatives (Polly, attente exponentielle), puis FAILED. |
| Webhook non installable | Mode planifié (horaire), message à l'utilisateur expliquant les droits nécessaires. |
| Webhook avec signature invalide | 401, journalisé en avertissement. |
| E-mail non délivré | Nouvelle tentative par Hangfire, possibilité de renvoi manuel. |
| Données insuffisantes | « N/A » ou « Données insuffisantes » avec le motif. |

Les journaux Serilog sont structurés (horodatage, niveau, identifiant de corrélation, utilisateur, dépôt). Ils ne contiennent jamais de mot de passe, de jeton ou de secret.

\newpage

# 17. Stratégie de tests

| Niveau | Périmètre | Outils |
|---|---|---|
| Unitaires backend | Détecteur de lien (tous les formats d'URL, chaque fournisseur), formules du moteur de métriques, vérification des signatures, transitions d'états. | xUnit, FluentAssertions, NSubstitute |
| Intégration backend | Requêtes EF Core sur un vrai PostgreSQL, adaptateurs GitHub/GitLab/Bitbucket et sondes auto-hébergées face à des réponses simulées. | Testcontainers, WireMock.Net, WebApplicationFactory |
| API et sécurité | Codes 401/404/409/422, isolation entre utilisateurs, protection SSRF. | WebApplicationFactory |
| Frontend | Composants, formulaires, hooks. | Vitest, Testing Library |
| Bout en bout (bonus) | Inscription → confirmation → connexion → création de projet → lien → tableau de bord. | Playwright, Mailpit |
| Intégration continue | Tous les tests à chaque push et pull request. | GitHub Actions |

| Cas limite | Résultat attendu |
|---|---|
| Dépôt vide | KPI à 0, DORA « UNAVAILABLE ». |
| Aucun pipeline CI | Taux de succès CI, CFR et FDRT « N/A ». |
| Moins de 3 PR fusionnées | CLT « INSUFFICIENT_DATA ». |
| Même webhook reçu deux fois | Un seul travail exécuté. |
| Synchronisation rejouée | Nombre d'enregistrements identique. |
| Autre utilisateur | 404 sur tout projet qui ne lui appartient pas. |
| Lien SSH, lien `.git`, lien vers une branche ou un fichier | Même dépôt détecté que l'URL web. |
| Lien vers un hôte interne (`http://127.0.0.1`, `10.x.x.x`) | Refus (protection SSRF). |
| Dépôt Bitbucket sans suivi de tickets | KPI tickets « N/A » avec motif. |

\newpage

# 18. Intégration et livraison continues (CI/CD) et DevSecOps

## 18.1 Qu'est-ce que GitHub Actions ?

GitHub Actions est le service d'automatisation intégré à GitHub. On décrit dans des fichiers YAML placés dans `.github/workflows/` une suite d'étapes (un *workflow*) que GitHub exécute automatiquement sur ses propres machines virtuelles (*runners*) lorsqu'un événement se produit : un `push`, l'ouverture d'une pull request, la création d'un tag, un déclenchement manuel ou une heure planifiée.

| Notion | Signification |
|---|---|
| Workflow | Un fichier YAML qui décrit un processus automatisé (ex. `ci.yml`). |
| Événement (`on`) | Ce qui déclenche le workflow (`push`, `pull_request`, `workflow_dispatch`, `schedule`). |
| Job | Un groupe d'étapes exécuté sur une même machine ; plusieurs jobs peuvent tourner en parallèle ou dépendre les uns des autres (`needs`). |
| Step | Une commande (`run: dotnet test`) ou une action réutilisable (`uses: actions/checkout@v4`). |
| Runner | La machine virtuelle (Ubuntu, Windows, macOS) qui exécute un job. |
| Secret | Une valeur sensible (mot de passe, clé SSH) chiffrée dans les paramètres du dépôt, injectée au moment de l'exécution. |
| Artefact | Un fichier produit par un job (rapport de tests, build) et conservé pour téléchargement. |
| Environnement | Une cible de déploiement (staging, production) avec ses secrets et ses règles d'approbation. |

Le résultat de chaque workflow apparaît dans l'onglet *Actions* du dépôt et sous forme de coche verte ou de croix rouge sur chaque commit et chaque pull request. Une règle de protection de branche empêche de fusionner une pull request tant que le pipeline n'est pas vert.

## 18.2 Pipeline retenu

```mermaid
flowchart LR
    A[Push ou Pull Request] --> B[Job backend<br/>restore, build, tests, couverture]
    A --> C[Job frontend<br/>npm ci, lint, tests, build]
    A --> S[Job sécurité<br/>Gitleaks, CodeQL, SonarQube Cloud]
    B --> D{Branche main ?}
    C --> D
    S --> D
    D -- Non --> X[Fin : statut affiché sur la PR]
    D -- Oui --> E[Build des images Docker]
    E --> T[Scan Trivy des images]
    T --> E2[Push vers GHCR]
    E2 --> F[Déploiement staging via SSH]
    F --> G{Tag v* publié ?}
    G -- Oui --> H[Approbation manuelle]
    H --> I[Déploiement production]
    G -- Non --> Y[Fin]
```

| Workflow | Déclencheur | Contenu |
|---|---|---|
| `ci.yml` | Chaque push et pull request | Backend : `dotnet restore`, `dotnet build`, `dotnet format --verify-no-changes`, `dotnet test` avec couverture et service PostgreSQL. Frontend : `npm ci`, `npm run lint`, `npm run test`, `npm run build`. |
| `cd.yml` | Push sur `main`, tags `v*` | Build et publication des images dans GHCR, déploiement staging, puis production après approbation. Activé dès réception des serveurs. |
| `security.yml` | Chaque push, pull requests + hebdomadaire | Socle DevSecOps du MVP (section 18.4). |

## 18.3 Pratiques associées

- **Stratégie de branches** : GitHub Flow. `main` est protégée ; chaque fonctionnalité est développée dans une branche `feature/...`, puis fusionnée par pull request après revue du coéquipier et pipeline vert.
- **Commits** : convention *Conventional Commits* (`feat:`, `fix:`, `docs:`, `ci:`…), utile aussi pour la métrique de reprise.
- **Versionnement** : SemVer, tags `v0.1.0`, `v0.2.0`, `v1.0.0` ; release GitHub à chaque tag (ce qui alimente la fréquence de déploiement de notre propre dépôt).
- **Auto-mesure** : le dépôt du projet est lui-même ajouté dans FlowLens, ce qui démontre l'outil sur des données réelles pendant la soutenance.
- **Dependabot** : mises à jour automatiques des dépendances NuGet, npm et des actions.

## 18.4 DevSecOps

Le socle DevSecOps fait partie du MVP et doit être opérationnel pour la séance du 26/12/2026. Les contrôles marqués « Bonus » viennent ensuite.

| Contrôle | Outil | Étape | Lot |
|---|---|---|---|
| Dépendances vulnérables (SCA) | Dependabot (alertes + mises à jour), `dotnet list package --vulnerable`, `npm audit` | Pull request + hebdomadaire | MVP |
| Secrets exposés | Gitleaks, *GitHub secret scanning* + *push protection* | Chaque push | MVP |
| Analyse statique (SAST) | CodeQL (C#, JavaScript/TypeScript) | Pull request + hebdomadaire | MVP |
| Qualité et sécurité du code | SonarQube Cloud (gratuit pour les dépôts publics), *quality gate* | Pull request | MVP |
| Images conteneurs | Trivy (vulnérabilités CRITICAL/HIGH bloquantes) | Après le build des images | MVP |
| Politique | Les contrôles MVP sont obligatoires dans la protection de `main` | Protection de branche | MVP |
| Analyse dynamique (DAST) | OWASP ZAP (baseline) | Après déploiement staging | Bonus |
| Nomenclature logicielle | SBOM CycloneDX | Release | Bonus |
| Signature des images | Cosign | Release | Bonus |

**[HYP]** SonarQube Cloud et CodeQL sont gratuits pour un dépôt public. Si le dépôt du projet est privé, CodeQL exige GitHub Advanced Security (payant) : on garde alors SonarQube Cloud (offre gratuite limitée) et Semgrep comme SAST de remplacement.

\newpage

# 19. Planification

Le temps est très court : trois séances restantes. Le travail est réparti entre deux rôles : **Dev A (backend, données, intégrations)** et **Dev B (frontend, CI/CD, e-mail, sécurité)**. **[HYP]** La répartition est indicative.

```mermaid
gantt
    title Planning FlowLens (décembre 2026)
    dateFormat  YYYY-MM-DD
    axisFormat  %d/%m
    section Phase 0 - Fondations
    Dépôt, solution .NET, React, CI           :p0, 2026-12-13, 2d
    section Phase 1 - Comptes
    Inscription, e-mail, connexion, profil     :p1, 2026-12-14, 3d
    Séance 1 (démo comptes + CI)               :milestone, m1, 2026-12-16, 0d
    section Phase 2 - Projets et GitHub/GitLab
    Projets, détection du lien, jetons         :p2, 2026-12-16, 2d
    Analyse GitHub + GitLab, KPI de base       :p3, 2026-12-17, 2d
    Séance 2 (démo projets + KPI)              :milestone, m2, 2026-12-19, 0d
    section Phase 3 - DORA, Bitbucket, auto-hébergé
    Métriques DORA, webhooks                   :p4, 2026-12-19, 3d
    Bitbucket, GitLab auto-hébergé, GHES       :p5, 2026-12-20, 3d
    section Phase 4 - DevSecOps et finitions
    DevSecOps (Dependabot, Gitleaks, CodeQL, Sonar, Trivy) :p6a, 2026-12-22, 3d
    Finitions, tests, CD, documentation        :p6, 2026-12-23, 3d
    Séance 3 (démo finale MVP)                 :milestone, m3, 2026-12-26, 0d
    section Après le MVP
    Objectifs bonus                            :p7, 2026-12-27, 14d
```

| Jalon | Date | Démonstration attendue |
|---|---|---|
| Séance 1 | 16/12/2026 | Dépôt Git organisé, pipeline CI vert, inscription (personnel + entreprise) avec e-mail de confirmation, connexion, page « Mes projets » vide. |
| Séance 2 | 19/12/2026 | Création d'un projet, collage d'un lien GitHub public, d'un lien GitLab privé (jeton demandé), analyse, liste des projets et KPI d'activité. |
| Séance 3 | 26/12/2026 | Métriques DORA avec badges, webhooks en temps réel, liens Bitbucket et GitLab auto-hébergé, pipeline CD prêt, socle DevSecOps actif (Dependabot, Gitleaks, CodeQL, SonarQube Cloud, Trivy), documentation. |

Le détail des tâches, avec cases à cocher, se trouve dans le fichier `03-etapes-de-realisation.md`.

# 20. Analyse des risques

| Risque | Probabilité | Impact | Mesure |
|---|---|---|---|
| Délai trop court pour tout le périmètre | Élevée | Élevé | MVP strict, objectifs bonus explicitement séparés, démonstrations à chaque séance. |
| Webhooks injoignables en local | Élevée | Moyen | Tunnel ngrok ; resynchronisation manuelle et planifiée. |
| Droits insuffisants pour créer un webhook | Moyenne | Faible | Mode SCHEDULED automatique. |
| Quotas API atteints sur de gros dépôts | Moyenne | Moyen | Incrémental, statut PARTIAL, reprise ; limiter la première collecte à 12 mois **[HYP]**. |
| Différences entre fournisseurs (GitHub, GitLab, Bitbucket) | Moyenne | Moyen | Modèle commun + adaptateurs + tests sur réponses enregistrées ; Bitbucket planifié après GitHub/GitLab. |
| Pas d'instance auto-hébergée disponible pour tester | Moyenne | Moyen | Utiliser une instance GitLab publique connue ou installer GitLab CE sur une VM ; sinon tests sur réponses enregistrées. |
| Abus de la détection de lien (SSRF) | Faible | Élevé | Filtrage des adresses IP privées, HTTPS seulement, délai court. |
| E-mails classés en spam / SMTP bloqué | Moyenne | Moyen | Mailpit pour la démo locale, fournisseur SMTP transactionnel en production. |
| Serveurs fournis tardivement | Moyenne | Moyen | CD prêt et testé sur une VM locale ; activation en fin de projet. |
| Fuite d'un jeton | Faible | Élevé | Chiffrement, secrets hors du code, scan de secrets. |
| Trop d'alertes DevSecOps à corriger avant le 26/12 | Moyenne | Moyen | Activer les scans dès la Phase 0 pour corriger au fil de l'eau ; seules CRITICAL/HIGH sont bloquantes. |
| Indisponibilité d'un membre du binôme | Faible | Élevé | Checklist partagée, revues croisées, documentation au fil de l'eau. |

# 21. Livrables et critères d'acceptation

| Livrable | Critère d'acceptation |
|---|---|
| Code source (dépôt GitHub) | Historique propre, branches et pull requests revues, README d'installation. |
| Application déployée | Accessible en HTTPS sur le serveur fourni (dès disponibilité). |
| Pipeline CI/CD | `ci.yml` vert sur `main` ; `cd.yml` déploie sur tag. |
| Socle DevSecOps | `security.yml` vert ; aucune vulnérabilité critique ouverte ; *quality gate* SonarQube Cloud au vert. |
| Cahier des charges | Le présent document. |
| Documentation technique | `02-projet-detaille.md` (architecture, diagrammes, API). |
| Suivi d'avancement | `03-etapes-de-realisation.md` à jour. |
| Documentation API | OpenAPI (Scalar / Swagger) accessible. |
| Démonstration | Scénario complet ci-dessous sur des dépôts réels. |

**Scénario de recette MVP :** (1) inscription en remplissant les informations personnelles et de l'entreprise ; (2) réception et clic du lien ; (3) connexion et arrivée sur « Mes projets » ; (4) création d'un projet et collage d'un lien GitHub public : analyse lancée sans jeton ; (5) création d'un projet avec un lien GitLab privé : la plateforme demande un jeton, puis analyse ; (6) même chose avec un lien Bitbucket et un lien GitLab auto-hébergé ; (7) affichage des KPI et des métriques DORA avec badges ; (8) un push sur un dépôt met à jour le tableau de bord sans action manuelle ; (9) un second utilisateur ne voit pas les projets du premier ; (10) pipeline CI vert et contrôles DevSecOps au vert.

# 22. Perspectives

- Plusieurs dépôts par projet avec métriques agrégées.
- OAuth GitHub/GitLab/Bitbucket et GitHub App (sans jeton à coller).
- Azure DevOps, Bitbucket Data Center, Gitea / Forgejo.
- Espaces d'équipe et partage de projets entre utilisateurs, si le besoin apparaît.
- Comparaison multi-projets, objectifs et alertes sur les métriques.
- Intégration de sources d'incidents (Jira, PagerDuty, Sentry) pour des métriques de stabilité directes.
- Rapports PDF automatiques hebdomadaires par e-mail.
- DevSecOps avancé (DAST, SBOM, signature des images) et observabilité (OpenTelemetry, Grafana).

\newpage

# Annexe A — Glossaire

| Terme | Définition |
|---|---|
| DORA | DevOps Research and Assessment, programme de recherche sur la performance de livraison logicielle. |
| KPI | Indicateur clé de performance. |
| PR / MR | Pull Request (GitHub) / Merge Request (GitLab) : demande de fusion d'une branche. |
| Webhook | Appel HTTP envoyé automatiquement par un service à une URL lorsqu'un événement se produit. |
| PAT | Personal Access Token : jeton d'accès personnel à l'API d'un fournisseur. |
| JWT | JSON Web Token, jeton signé prouvant l'identité de l'utilisateur. |
| CI / CD | Intégration continue / livraison (ou déploiement) continu(e). |
| DevSecOps | Intégration des contrôles de sécurité dans la chaîne DevOps. |
| Idempotence | Propriété d'une opération qui, rejouée, produit le même résultat. |
| Bus factor | Nombre minimal de personnes dont le départ bloquerait le projet. |
| Code churn | Volume de lignes ajoutées et supprimées. |
| Proxy | Mesure approchée d'une métrique quand la source idéale n'existe pas. |
| GHCR | GitHub Container Registry, registre d'images Docker de GitHub. |
| MVP | Produit minimum viable : le noyau livré en priorité. |
| Projet | Espace créé par l'utilisateur, nommé, qui contient le lien d'un dépôt et affiche son tableau de bord. |
| Auto-hébergé (self-hosted) | Instance d'une plateforme Git installée sur les serveurs d'une entreprise (ex. GitLab self-managed, GitHub Enterprise Server). |
| GHES | GitHub Enterprise Server, version auto-hébergée de GitHub. |
| SSRF | Server-Side Request Forgery : attaque qui pousse le serveur à appeler une adresse interne ; à éviter lors du sondage d'un lien. |
| Objectif bonus (stretch goal) | Fonctionnalité prévue, réalisée seulement si le MVP est terminé à temps. |

# Annexe B — Récapitulatif des hypothèses

| # | Hypothèse |
|---|---|
| H1 | Accès aux dépôts privés par jeton d'accès collé par l'utilisateur ; OAuth en bonus. |
| H2 | Un projet contient un seul dépôt au MVP ; plusieurs en bonus. |
| H3 | Jeton technique de la plateforme pour lire les dépôts publics GitHub sans quota de 60 requêtes/heure. |
| H4 | Resynchronisation horaire des projets sans webhook, nocturne pour tous. |
| H5 | Auto-hébergé au MVP : GitLab self-managed et GitHub Enterprise Server ; Bitbucket Data Center et Gitea en bonus. |
| H6 | Workers Hangfire dans le même processus que l'API. |
| H7 | Environnement de staging si le serveur le permet. |
| H8 | Première collecte limitée aux 12 derniers mois pour les gros dépôts (paramétrable). |
| H9 | Seuils Elite/High/Medium/Low paramétrables. |
| H10 | Fournisseur SMTP transactionnel en production, Mailpit en local. |
| H11 | Répartition Dev A / Dev B indicative. |
| H12 | Dépôt du projet public pour bénéficier gratuitement de CodeQL et SonarQube Cloud. |

# Annexe C — Matrice de traçabilité

| Objectif | Exigences | Cas d'utilisation | Tests |
|---|---|---|---|
| O1 | EF-01 à EF-12 | CU-01 à CU-04 | Tests API auth, e2e inscription |
| O2 | EF-13 à EF-17 | CU-05, CU-06 | Tests API projets, isolation entre utilisateurs |
| O3 | EF-18 à EF-26 | CU-07, CU-08 | Tests unitaires du détecteur de lien, tests adaptateurs (WireMock) |
| O4 | EF-27 à EF-36 | CU-10, CU-11 | Tests signature, idempotence, états |
| O5 | EF-37, EF-40 | CU-09 | Tests unitaires moteur DORA |
| O6 | EF-38, EF-39, EF-41 | CU-09 | Tests unitaires KPI, requêtes SQL |
| O7 | ENF-12, ENF-15, F20 | — | Pipelines `ci.yml`, `cd.yml`, `security.yml` |

