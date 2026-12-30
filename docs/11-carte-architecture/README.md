# Carte de l'architecture

Carte de FlowLens faite avec [OpenFlowKit](https://github.com/openflowkit/openflowkit) à partir du code. Elle montre les parties principales, pas chaque fichier, et ne se met pas à jour toute seule. Dernière vérification : 30/12/2026.

## 1. Vue d'ensemble

![Vue d'ensemble](1-overview.svg)

## 2. Services

![Services](2-services.svg)

## 3. Dans l'API

![Dans l'API](3-inside-api.svg)

## 4. Dans le site React

![Dans le site React](4-inside-react-site.svg)

## 5. Livraison et hébergement

![Livraison et hébergement](5-deployment.svg)

## Modifier la carte

- `flowlens.openflow.json` : à importer dans OpenFlowKit (bouton d'import de la page d'accueil).
- `flowlens.ofk` : la même carte en texte, avec les étapes d'une synchronisation.
- Ces deux fichiers couvrent les schémas 1 à 4. Le schéma 5 (`5-deployment.svg`) se modifie directement.
