# Le Casse — contexte pour Claude

Escape game **mobile coopératif à 2 joueurs**, projet scolaire **solo**, rendu le **30 novembre 2026** (démo + documentation PDF).
L'utilisateur parle français : répondre en français.

- **Infiltré** : 1re personne dans une banque sur 2 niveaux (RDC + sous-sol), joystick virtuel + bouton Interagir.
- **Support** : assis (chaise pivotante) dans une camionnette, 6 écrans de vidéosurveillance, plan électrique, note du coffre, commande de coupure.
- Communication par **chat texte** uniquement.
- 4 énigmes : tableaux (le Support voit sur caméra le bon tableau via un marqueur visible des seules caméras), boîtier électrique (code LCD → fil à couper d'après le plan), coffre (séquence de 3 symboles dictée par le Support), levier + coupure de courant à maintenir **en même temps**. Chrono 15 min, pénalité 20 s par erreur.

## Stack

- Unity **6000.6.0f1**, URP, **nouveau Input System uniquement** (jamais la classe `Input`).
- Réseau **Photon PUN2 2.47** (App ID renseigné, région fixée à `eu` dans `LobbyManager`).
- UI : uGUI legacy (`Text`, `InputField`), pas TextMeshPro.
- Modèles 3D de l'utilisateur (Blender → .glb, importés par `com.unity.cloud.gltfast`) : `Assets/Resources/Banque_3D/` (17 pièces) et `Assets/Resources/Camionnette 3D/Camionnette.glb`.

## Règle n°1 : les scènes sont générées par script

`Assets/Editor/GameSceneBuilder.cs`, menu **Le Casse > Construire les scènes** → **écrase** `Lobby.unity` et `Game.unity`.

- Toute modification de scène se fait **dans le builder**, jamais à la main dans la scène (elle serait perdue au prochain build).
- Après une modif du builder, il faut relancer la construction pour la voir. Prévenir l'utilisateur : « tu n'as rien changé » est déjà arrivé parce que la scène n'avait pas été reconstruite.
- Si l'utilisateur est en Play Mode ou a une scène modifiée non sauvegardée, ne pas reconstruire : lui demander d'abord.
- Les textures/sprites générés doivent être sauvés comme vrais assets (`Assets/Generated/*.png`, `SaveGenerated`), sinon ils ne survivent pas à la sauvegarde de scène.
- Les éléments du modèle .glb sont référencés **par nom** (`FindPart`, `PartBounds`) : une exception est levée si un nom disparaît à un réexport Blender.

## Architecture runtime (`Assets/Scripts/`)

- `GameManager` : rôle local (master client = Infiltré ; en local, bouton « Changer de rôle »). Active `RigInfiltre` ou `RigSupport`.
- `PuzzleManager` : **toute** la logique des énigmes, **autoritaire côté master** via `RaiseEvent` (10 action client→master, 11 maintien, 12 état master→clients). Valeurs actuellement **fixes** (tableau 3, fil bleu, séquence du coffre…).
- `ChatManager` (RaiseEvent 20, écho local hors réseau), `ChatView`, `ChatSendButton`, `ChatUnreadBadge`, `PanelToggle`.
- `LobbyManager` (code de salle 5 caractères, room à 2, `LoadLevel`), `LobbyScreens` (écrans + fondu), `LobbyButton`.
- `InspectionController` (partagé, sous `_Managers`) : zoom/orbite sur un objet via un `InspectPoint`.
- `Door`, `ElevatorCall` (téléport RDC↔SS), `CameraFeedDisplay` (RenderTexture par écran), `PaintingMarker` (layer `CameraOnly`).
- UI : `VirtualJoystick`, `UiPressScale`, `LobbyFx`, `SafeAreaFitter`, `LiveText`, `PuzzlePanels` + `PuzzleButton`.
- Canvas : HUD de chaque rig (ordre 10), `UI_Partage` (ordre 20 : chrono, toast, chat, écran de fin) pour rester au-dessus des panneaux d'énigme.

## Direction visuelle (validée par l'utilisateur)

Palette « braquage » sombre : or/laiton `ColorAccent` (actions principales), gris-bleu `ColorNeutral`, bleu-teal `ColorInfo` (chat), rouge `ColorDanger`.
Polices : **Orbitron** (titres, gros boutons) + **Open Sans** (texte), dans `Assets/Fonts/`. Orbitron contient les accents français.
Composants réutilisables dans le builder : `MakeCard`, `MakeLabel`, `RestyleLabel`, `AddStroke`, `AddDropShadow`, `MakeMenuButton`, `MakeModalScreen`, `MakeJoystick`.
Lobby, chat et joystick sont au nouveau style. **Pas encore** : bouton Interagir, « Changer de rôle », panneaux d'énigmes.

## Tester (MCP Unity : `Unity_RunCommand`)

- Le MCP Unity est indisponible quelques secondes après chaque recompilation : réessayer.
- Le rechargement de domaine est désactivé dans l'éditeur : l'état statique (connexion Photon, singletons) peut persister entre deux Play.
- Ne jamais faire `OpenScene` et `isPlaying = true` dans le même appel (ouverture asynchrone).
- Capture d'UI : passer le canvas en `ScreenSpaceCamera`, `cam.Render()` vers une RenderTexture, sauver en PNG dans le scratchpad, puis recharger la scène **sans sauver**.
- Petits espaces (camionnette < 3 m) : préférer des tests physiques (`Physics.OverlapBox`, raycast depuis le rig) à la capture SceneView.
- Placement contre un mur : distance ≥ demi-épaisseur du mur + 0,1 m.
- En Play Mode, la souris de l'éditeur fait tourner `VanLookController` et fausse les raycasts « regard central ».

## État et suite (au 22 octobre 2026)

Fonctionne : netcode testé à 2 vrais joueurs, 4 énigmes, chat, inspection, portes, ascenseur, escalier, lobby et HUD refaits.

Non vérifié / dettes : un build téléphone a été fait **avant** la banque .glb, jamais avec la nouvelle carte ; chat jamais testé entre deux instances ; portes synchronisées (RaiseEvent 30, `Door.cs`, 22 octobre) mais **jamais testées en réseau** ; glisser/pincer de l'inspection jamais testé au doigt ; paysage seul et identifiant `com.dyx95.lecasse` réglés le 22 octobre ; aucun son (MusicManager sans clip) ; difficulté jugée trop facile ; PDF de doc périmé pour la banque ; réserve inaccessible dans un modèle de pièce.

Plan recommandé (conseil du 21 octobre) :
1. Bloquer le paysage, cacher « Changer de rôle » hors éditeur, **premier build Android** et partie complète sur téléphone(s).
2. Corriger ce qui casse : synchroniser les portes (propriétés de salle ou RPC bufferisé), vérifier le chat, le tactile.
3. Test par deux joueurs qui ne connaissent pas le jeu, puis difficulté aléatoire tirée par le master et synchronisée.
4. Son, restyle des éléments restants, doc écrite au fil de l'eau.
5. Dernière semaine : gel du code, répétitions, vidéo de secours (le Wi-Fi d'un lycée peut bloquer Photon).

## Conventions

- Commentaires et noms d'objets en français, dans le style existant (commentaires courts qui expliquent le *pourquoi*).
- Ne pas commiter sans demande. L'utilisateur commite lui-même.
- Toujours dire clairement ce qui a été testé et ce qui ne l'a pas été.
