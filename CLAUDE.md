# Le Casse — contexte pour Claude

Escape game **mobile coopératif à 2 joueurs**, projet scolaire **solo**, rendu le **30 novembre 2026** (démo + documentation PDF).
L'utilisateur parle français : répondre en français.

- **Infiltré** : 1re personne dans une banque sur 2 niveaux (RDC + sous-sol), joystick virtuel + bouton Interagir.
- **Support** : assis (chaise pivotante) dans une camionnette, 6 écrans de vidéosurveillance, manuel des fils, papier taché du coffre, ordinateur (`Commande_Ordinateur`) et bouton rouge (`Commande_Coupure`).
- Communication par **chat texte** uniquement.
- Le casse (refonte du 11 novembre, valeurs **tirées au hasard** par le master) : 0. bon tableau du hall (cadre rouge visible des seules caméras) → code du digicode du bureau du directeur (post-it = symbole taché du coffre) ; 1. armoire du local technique SS : vrais fils à couper, règle du manuel du Support selon code LCD + ordre des fils → caméras « SIGNAL PERDU », chambre forte déverrouillée ; 2. code sur le flanc du boîtier du levier → tapé par le Support sur l'ordi + bouton rouge → l'Infiltré abaisse le levier pendant la coupure → alarme coupée ; 3. molette du coffre (`Porte_Coffre_Central_Battant`, 6 symboles) tournée sur 3 symboles → porte ouverte ; 4. diamant → sortir de la banque par l'entrée = victoire (`ExitZone` : emprise de `Dalle_Sol` + 0,6 m, depuis le 27 novembre ; `Zone_Sortie` n'est plus utilisée), écran de fin avec les badges du serveur. Chrono 15 min, pénalité 20 s par erreur. Spécification des objets Blender : `Outils/prompt_blender_enigmes.md`.

## Stack

- Unity **6000.6.0f1**, URP, **nouveau Input System uniquement** (jamais la classe `Input`).
- Réseau **Photon PUN2 2.47** (App ID renseigné, région fixée à `eu` dans `LobbyManager`).
- UI : uGUI legacy (`Text`, `InputField`), pas TextMeshPro.
- Modèles 3D de l'utilisateur (Blender → .glb, importés par `com.unity.cloud.gltfast`) : `Assets/Resources/carte_complete_enigmes.glb` (banque 2 niveaux + quartier + camionnette `Camionnette_Racine` où s'installe le Support, depuis le 10 novembre). `Banque_3D/` et `Camionnette 3D/` ne sont plus utilisés. Source : `Documents\Banque_Etage\carte_complete_enigmes.blend`.
- Matériaux procéduraux Blender = blancs à l'export glTF : `Outils/extraire_couleurs_blend.py` (Blender en arrière-plan, .blend non sauvé) écrit `Assets/Editor/carte_couleurs.json`, appliqué par `ApplyMapColors` (copies dans `Assets/Generated/Carte`). À relancer si les matériaux changent.
- Corps de l'Infiltré pour les caméras : `Avatar_Infiltre` (pack Mini Simple Characters, `mini simple demo_02`), layer `CameraOnly`, position synchronisée par `InfiltreAvatar` (RaiseEvent 40).
- Carte : collisions = maillages `COL_*` / `COLB_*` du modèle (rendus invisibles par le builder). Défauts d'export contournés dans `BuildBanque` (dalles extérieures centrées sur l'origine, chaussée et plafond du sous-sol non percés) : à corriger sous Blender.

## Règle n°1 : les scènes sont générées par script

`Assets/Editor/GameSceneBuilder.cs`, menu **Le Casse > Construire les scènes** → **écrase** `Lobby.unity` et `Game.unity`.

- Toute modification de scène se fait **dans le builder**, jamais à la main dans la scène (elle serait perdue au prochain build).
- Après une modif du builder, il faut relancer la construction pour la voir. Prévenir l'utilisateur : « tu n'as rien changé » est déjà arrivé parce que la scène n'avait pas été reconstruite.
- Si l'utilisateur est en Play Mode ou a une scène modifiée non sauvegardée, ne pas reconstruire : lui demander d'abord.
- Les textures/sprites générés doivent être sauvés comme vrais assets (`Assets/Generated/*.png`, `SaveGenerated`), sinon ils ne survivent pas à la sauvegarde de scène.
- Les éléments du modèle .glb sont référencés **par nom** (`FindPart`, `PartBounds`) : une exception est levée si un nom disparaît à un réexport Blender.

## Architecture runtime (`Assets/Scripts/`)

- `GameManager` : rôle local (master client = Infiltré ; en local, bouton « Changer de rôle »). Active `RigInfiltre` ou `RigSupport`.
- `PuzzleManager` : **toute** la logique du casse, **autoritaire côté master** via `RaiseEvent` (10 action client→master, 12 état master→clients, tirage compris). Règles des fils dans `CorrectWire()` **et** `ManualText` : les modifier ensemble.
- Décor du casse (créé par `BuildEnigmes` du builder) : `PuzzleTrigger` (fil, levier, diamant, bouton rouge), `PuzzleText3D` (codes affichés sur les plans `_Etiquette` / `_Ecran`), `WireSet` (ordre et coupe des fils), `SafeDial` (molette), `PuzzleVisuals` (voyants, levier, sirène, diamant), `ExitZone`, `KeypadPanel` (digicode, ordi). `Door` : `lockStep` (verrouillée jusqu'à une étape), `openStep` (s'ouvre seule).
- `ServeurCasse` + dossier `Serveur/` (Node.js sans dépendance, ajouté le 24 novembre pour l'exigence « données sur un serveur » du sujet) : config des parties (niveau, chrono, pénalité, coupure, messages) téléchargée au lancement, copie locale en secours ; résultat POSTé par le master en fin de partie, badges renvoyés et diffusés dans l'état (EvState index 12-13). URL dans `Assets/Resources/serveur_url.txt`. Tests serveur : `node --test` dans `Serveur/`.
- `ChatManager` (RaiseEvent 20, écho local hors réseau), `ChatView`, `ChatSendButton`, `ChatUnreadBadge`, `PanelToggle`.
- `LobbyManager` (code de salle 5 caractères, room à 2), `LobbyScreens` (écrans + fondu), `LobbyButton`.
- `IntroLoader` : vidéo `Resources/intro_le_casse` (56 s, sans son) jouée pendant le chargement asynchrone de Game, scène activée seulement à la fin (ou « Passer », visible une fois chargé). Chaque joueur la lance lui-même quand la salle est pleine : `AutomaticallySyncScene = false`, file de messages Photon en pause jusqu'à l'activation.
- `InspectionController` (partagé, sous `_Managers`) : zoom/orbite sur un objet via un `InspectPoint` (near clip abaissé à 0,02 m pendant l'inspection).
- `HeldItemViewer` (Support) : manuel des fils et feuille du coffre pris en main, objets 3D sous la caméra du Support (`MakeHeldManual` / `MakeHeldPaper` : copie du maillage du modèle + canvas world-space recto/verso), glisser = rotation libre, pincer = distance. Manuel = livret `HeldBook` (pages dans `ManualPages`, règles au chapitre 5 = page 6, géométrie créée au 1er affichage, boutons ‹ › `PagePrev/PageNext`). Feuille encombrée de fausses pistes : `HeldPaperView`. Faces imprimées masquées de dos par `FaceCull` (sinon le texte transparaît en miroir).
- `ZoomPoint` (bouton « Zoomer » de l'Infiltré, via `CrosshairInteractor` : papier derrière le bon tableau, code du boîtier du levier) ; `CameraScreenCycler` (flèches ‹ › du Support entre les 6 écrans, ordre haut puis bas, gauche à droite). `GameManager.ApplyRole` quitte inspection / document tenu avant de changer de rôle.
- `Door`, `ElevatorCall` (téléport RDC↔SS), `CameraFeedDisplay` (RenderTexture par écran, « SIGNAL PERDU » après la coupure), `PaintingMarker` (layer `CameraOnly`, masque aussi le tableau décroché chez le Support).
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
- Capture d'UI : passer le canvas en `ScreenSpaceCamera` sur une caméra **temporaire placée loin sous la carte** (sinon le décor passe devant), `cam.Render()` vers une RenderTexture, sauver en PNG dans le scratchpad, puis recharger la scène **sans sauver** (ou faire ça en Play Mode).
- Modifier un script pendant le Play Mode casse la partie en cours (recompilation) : arrêter le Play avant.
- Captures de vérification : utiliser la **vraie caméra du joueur** (near clip 0,3 m), pas une caméra temporaire à 0,02 m qui masque les problèmes de coupe. L'inspection abaisse le near clip à 0,02 m.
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
