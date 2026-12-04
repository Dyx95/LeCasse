# Le Casse

Escape game mobile **coopératif à deux joueurs**, réalisé sous Unity 6 avec Photon PUN 2 et un serveur de données Node.js.

Un joueur, **l'Infiltré**, se déplace en vue à la première personne dans une banque. L'autre, **le Support**, reste dans une camionnette devant six écrans de vidéosurveillance, avec un manuel technique et un ordinateur. Aucun des deux ne peut gagner seul : l'un voit les énigmes, l'autre a les solutions, et ils ne communiquent que par un chat texte. Les valeurs de chaque partie (codes, fils, symboles du coffre) sont tirées au hasard. Chrono de 15 minutes, 20 secondes de pénalité par erreur.

## Rendu

| Élément | Où |
|---|---|
| Jeu Android (`LeCasse.apk`) | [Releases](https://github.com/Dyx95/LeCasse/releases/latest) |
| Jeu Windows (`LeCasse_Windows.zip`) | [Releases](https://github.com/Dyx95/LeCasse/releases/latest) |
| Compte-rendu | [Documentation/Le_Casse_Compte_Rendu.pdf](Documentation/Le_Casse_Compte_Rendu.pdf) |
| Code du jeu | [Assets/Scripts/](Assets/Scripts/) et [Assets/Editor/](Assets/Editor/) |
| Serveur de données | [Serveur/](Serveur/) |

## Jouer

1. Installer le jeu sur deux appareils : `LeCasse.apk` sur Android (Android 8.0 minimum, autoriser les sources inconnues), ou dézipper `LeCasse_Windows.zip` et lancer `LeCasse.exe`. Un téléphone et un PC peuvent jouer ensemble.
2. Les deux appareils doivent avoir accès à Internet (Photon Cloud, région Europe).
3. Le premier joueur appuie sur **Créer partie** et donne le code de salle à 5 caractères à l'autre, qui appuie sur **Rejoindre partie**.
4. La partie démarre quand la salle est pleine : le créateur est l'Infiltré, l'autre le Support.

Le serveur de données est facultatif : sans lui, le jeu utilise la configuration par défaut (niveau Normal) et n'affiche pas de badges. Les builds fournis cherchent le serveur à l'adresse `http://127.0.0.1:3000`, donc seul le jeu Windows lancé sur le PC du serveur s'y connecte. Pour relier des téléphones, voir [Serveur/README.md](Serveur/README.md).

## Serveur de données

```bash
cd Serveur
node server.js        # Node.js 18+, aucune dépendance, port 3000
node --test           # tests automatiques
```

La page d'administration (`http://localhost:3000/`, jeton par défaut `lecasse`) permet de changer le niveau, le chrono, les pénalités et les messages sans recompiler le jeu, et affiche les statistiques des parties.

## Ouvrir le projet Unity

- Unity **6000.6.0f1** (URP, nouveau Input System).
- Les scènes `Lobby` et `Game` sont **générées par script** : menu **Le Casse › Construire les scènes** (`Assets/Editor/GameSceneBuilder.cs`), à partir du modèle 3D `Assets/Resources/carte_complete_enigmes.glb` réalisé sous Blender.
- Build : File › Build Profiles › Android ou Windows.

## Organisation

| Chemin | Contenu |
|---|---|
| `Assets/Scripts/` | Scripts du jeu (C#) : `PuzzleManager` (logique du casse, autoritaire chez le master), `GameManager`, `LobbyManager`, `ServeurCasse`, chat, caméras… |
| `Assets/Editor/GameSceneBuilder.cs` | Construction automatique des scènes |
| `Assets/Resources/` | Carte 3D, vidéo d'introduction, adresse du serveur |
| `Serveur/` | Serveur de données, page d'administration et tests |
| `Outils/` | Script Blender d'extraction des couleurs des matériaux |
| `Documentation/` | Compte-rendu du projet |
