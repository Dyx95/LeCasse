# Serveur de données du Casse

Petit serveur HTTP (Node.js, aucune dépendance) qui contient les données modifiables du jeu :

- **la configuration des parties** : niveau de difficulté actif, chrono, pénalité par erreur, durée de la coupure de courant, messages affichés aux joueurs ;
- **les badges** et leurs conditions d'obtention ;
- **les résultats** de toutes les parties (statistiques consultables sur la page d'administration).

Le jeu télécharge la configuration à son lancement et envoie le résultat à la fin de chaque partie.
Sans serveur, il reste jouable : il utilise la dernière configuration reçue, ou les valeurs par défaut.

## Lancer

Node.js 18 ou plus récent.

```bash
cd Serveur
ADMIN_TOKEN=un-mot-de-passe node server.js   # PORT=3000 par défaut
```

- Page d'administration : `http://<adresse>:3000/`
- Tests : `node --test` (7 tests : config, badges, validation, jeton)

| Variable | Défaut | Rôle |
|---|---|---|
| `PORT` | `3000` | Port d'écoute |
| `ADMIN_TOKEN` | `lecasse` | Jeton demandé pour modifier la configuration |
| `DATA_DIR` | `./data` | Dossier de `config.json` et `parties.json` |

## Relier le jeu au serveur

1. Trouver l'adresse du PC sur le réseau local (`ip addr` sous Linux, `ipconfig` sous Windows), par exemple `192.168.1.42`.
2. Écrire `http://192.168.1.42:3000` dans `Assets/Resources/serveur_url.txt`.
3. Refaire le build Android. Le PC et les téléphones doivent être sur le même réseau Wi-Fi, et le pare-feu du PC doit laisser passer le port 3000.

Pour un serveur en ligne (Render, Railway, un VPS…), mettre son adresse `https://…` dans le même fichier.

## API

| Méthode | Route | Rôle |
|---|---|---|
| `GET` | `/api/config` | Config pour le jeu : niveau actif + messages |
| `POST` | `/api/parties` | Enregistre un résultat, répond avec les badges gagnés |
| `GET` | `/api/stats` | Statistiques et 10 dernières parties |
| `GET` | `/api/admin/config` | Config complète (tous les niveaux, badges) |
| `PUT` | `/api/admin/config` | Remplace la config (en-tête `X-Admin-Token`), validée avant écriture |
| `GET` | `/api/sante` | Vérifie que le serveur répond |

Exemple de résultat envoyé par le jeu :

```json
{ "resultat": "victoire", "difficulte": "normal", "tempsRestantSec": 320, "dureeSec": 580,
  "erreurs": 0, "etapes": 5, "reseau": true }
```

## Modifier les badges

Les badges sont dans `data/config.json`, liste `badges`. Conditions possibles (toutes doivent être vraies) :
`victoire` (booléen), `maxErreurs`, `minTempsRestantSec`, `difficulte` (id d'un niveau).
Le serveur valide le fichier au démarrage et refuse de démarrer s'il est incohérent.
