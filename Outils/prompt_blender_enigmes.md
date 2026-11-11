# Prompt — modifier `carte_complete_enigmes.blend` pour les nouvelles énigmes de « Le Casse »

## Contexte

Tu travailles sur le fichier Blender `Documents\Banque_Etage\carte_complete_enigmes.blend`. C'est la carte complète d'un escape game mobile coopératif à 2 joueurs fait sous Unity : une banque sur 2 niveaux (RDC + sous-sol), le quartier autour, et une camionnette (`Camionnette_Racine`) garée devant.

- **L'Infiltré** se déplace à la 1re personne dans la banque.
- **Le Support** reste assis sur une chaise pivotante dans la camionnette, avec 6 écrans de vidéosurveillance.
- Les deux joueurs ne communiquent que par chat texte. Chaque énigme oblige l'un à donner à l'autre une information qu'il est seul à voir.

Le fichier est exporté en `.glb` puis importé dans Unity. Un script Unity retrouve les objets **par leur nom exact** pour les animer, les rendre interactifs ou y afficher du texte. Les noms donnés ici sont donc obligatoires, à la lettre.

## L'histoire que les énigmes doivent raconter

Le but du jeu : voler **le gros diamant** caché dans le coffre central de la chambre forte, puis ressortir jusqu'à la camionnette. Chaque énigme ouvre l'accès à l'étape suivante :

1. **Les tableaux du hall (RDC) → le code du bureau du directeur.**
   Le Support voit sur ses caméras lequel des 5 tableaux est le bon (un marqueur visible seulement à la caméra). L'Infiltré le décroche : derrière, sur le mur, il trouve le code de la porte du bureau du directeur et le tape sur un digicode à côté de la porte.
2. **Le bureau du directeur → le symbole manquant du coffre.**
   Sur le bureau, un post-it porte l'un des trois symboles du code du coffre. Le Support a les deux autres sur un papier taché.
3. **L'armoire électrique du local technique (sous-sol) → coupure de l'électricité.**
   L'Infiltré lit un code sur l'écran LCD et décrit les fils. Le Support déchiffre son manuel et lui dit quel fil couper. L'Infiltré coupe vraiment le fil. Les caméras de surveillance et la sécurité tombent : la porte blindée et la grille de la chambre forte peuvent s'ouvrir.
4. **Le boîtier de désactivation de la chambre forte → coupure de l'alarme.**
   L'Infiltré lit un code sur le côté du boîtier du levier et le transmet. Le Support le tape sur l'ordinateur de la camionnette puis appuie sur le gros bouton rouge : l'alimentation de l'alarme est coupée quelques secondes. Pendant cette fenêtre, et seulement à son signal, l'Infiltré abaisse le levier : l'alarme est désactivée.
5. **Le coffre → le diamant.**
   L'Infiltré tourne réellement la molette du coffre sur les 3 symboles (2 lus par le Support, 1 trouvé dans le bureau). La porte s'ouvre. Il entre dans le coffre, prend le diamant sur son socle et ressort de la banque jusqu'à l'arrière de la camionnette pour gagner.

**Important :** les codes, le bon tableau, le fil à couper et le symbole manquant sont **tirés au hasard à chaque partie** par le jeu. **N'écris aucun code, chiffre ou symbole de solution dans le modèle.** Partout où un texte doit apparaître, place un **plan plat vide** (détail plus bas). Unity y affichera la valeur de la partie.

## Règles techniques (à respecter pour tous les objets)

1. **Noms exacts.** Utilise les noms donnés ci-dessous, sans suffixe `.001`. Les noms sont uniques dans tout le fichier.
2. **Ne renomme et ne supprime aucun objet existant** cité dans ce document, ni aucun objet `COL_*`, `COLB_*`, `Sol_*`, `Porte_*`, `Camera_*`, `Tableau_Hall_*`, `Ecran_*`, `Chaise_Bureau`. Unity s'arrête avec une erreur si un nom disparaît.
3. **Une pièce mobile = un objet séparé**, avec son **origine sur l'axe de rotation** ou de déplacement :
   - porte, couvercle : origine sur la charnière ;
   - molette : origine au centre, axe de rotation perpendiculaire à la porte du coffre ;
   - levier : origine sur l'axe du levier ;
   - bouton : origine au centre de sa base.
4. **Applique rotation et échelle** (Ctrl+A → Rotation & Scale) sur chaque nouvel objet. Un objet mobile doit rester droit dans ses axes locaux.
5. **Plans de texte** (objets se terminant par `_Etiquette` ou `_Ecran`) : un simple plan rectangulaire, posé à 2 mm devant la surface qui le porte, normale tournée vers le joueur, matériau uni (blanc cassé pour une étiquette papier, noir pour un écran). Unity remplace son contenu par du texte.
6. **Collisions.** Tout nouvel objet sur lequel le joueur pourrait buter (socle, meuble, mur de coffre) reçoit un maillage de collision simple (boîte ou quelques faces), nommé `COL_` + nom de l'objet, ex. `COL_Diamant_Socle`. Les petits objets posés sur un meuble (post-it, manuel, papier, bouton) n'en ont pas besoin. Le joueur est une capsule de **0,6 m de diamètre et 1,8 m de haut** : tout passage doit faire **au moins 0,9 m de large et 2,0 m de haut**.
7. **Matériaux :** Principled BSDF avec une **couleur de base fixe** (pas de textures procédurales ni de nœuds compliqués). Les nœuds procéduraux s'exportent en blanc. Un script relit ensuite la couleur de base de chaque matériau.
8. **Camionnette :** tout nouvel objet de l'intérieur doit être **enfant de `Camionnette_Visuel_LOD0`** (comme `Bureau`, `Bureau_Clavier`, `Chaise_Bureau`, `Ecran_Bas_1`…), pour bouger avec la camionnette.

## Objets à créer ou modifier, énigme par énigme

### 1. Tableaux du hall → code du bureau du directeur

Existant : `Tableau_Hall_I` à `Tableau_Hall_V`. Ne pas les renommer.

À créer :
- **`Tableau_Hall_I_Etiquette` … `Tableau_Hall_V_Etiquette`** (5 objets) : un plan papier d'environ 12 × 8 cm, collé **sur le mur derrière chaque tableau**, centré, entièrement caché tant que le tableau est accroché. Le code sera affiché seulement sur celui du bon tableau.

### 2. Bureau du directeur → digicode et post-it

Existant : `Porte_Bureau_Directeur_Battant` (origine sur la charnière, à vérifier), `Porte_Bureau_Directeur_Huisserie`, `Bureau_Directeur_Bureau_01`, `Sol_Bureau_Directeur`.

À créer :
- **`Digicode_Bureau_Directeur`** : un boîtier de digicode mural (environ 8 × 12 × 3 cm) **côté couloir**, à côté de la poignée, à 1,3 m du sol, avec un petit clavier 3 × 4 modélisé en relief.
- **`Digicode_Bureau_Directeur_Ecran`** : plan noir d'environ 6 × 1,5 cm en haut du digicode (Unity y affiche les chiffres tapés).
- **`Bureau_Directeur_PostIt`** : post-it jaune (7,5 × 7,5 cm, épaisseur 1 mm) posé à plat sur le plateau de `Bureau_Directeur_Bureau_01`, bien visible depuis la chaise visiteur.
- **`Bureau_Directeur_PostIt_Etiquette`** : plan de texte sur le post-it (Unity y dessine le symbole manquant).

### 3. Armoire électrique → couper les fils

Existant : `Armoire_Electrique_Corps`, `Armoire_Electrique_Porte`, `Ecran_LCD_Boitier`, `Fil_Blanc`, `Fil_Bleu`, `Fil_Jaune`, `Fil_Noir`, `Fil_Rouge`, `Fil_Vert`.

À modifier ou créer :
- **`Armoire_Electrique_Porte`** : origine sur la charnière (la porte s'ouvre pour montrer les fils).
- **Les 6 fils** : à l'intérieur de l'armoire, **côte à côte et à intervalles réguliers**, d'un bornier en haut à un bornier en bas, bien visibles de face quand la porte est ouverte. **Les 6 fils doivent avoir exactement la même forme** (dupliqués les uns des autres) et ne différer que par le matériau. Unity pourra ainsi changer leur ordre à chaque partie.
- **Fils coupés** : pour chaque fil, deux moitiés déjà coupées, nommées `Fil_Rouge_Coupe_A` (moitié haute) et `Fil_Rouge_Coupe_B` (moitié basse), même chose pour `Blanc`, `Bleu`, `Jaune`, `Noir`, `Vert` (12 objets). Ce sont les mêmes fils coupés au milieu, avec les deux bouts écartés d'environ 3 cm et légèrement pendants, l'âme en cuivre visible à la coupe (petit cylindre orange). Elles sont superposées au fil entier, au même endroit. Unity cache le fil entier et affiche les deux moitiés au moment de la coupe.
- **`Ecran_LCD_Boitier_Ecran`** : plan noir sur la face de l'écran LCD (Unity y affiche le code).
- **`Armoire_Electrique_Etiquette`** (facultatif) : plan sur l'intérieur de la porte pour une plaque « ATTENTION 230 V ».

### 4. Chambre forte : sécurité, boîtier de désactivation et levier

Existant : `Porte_Chambre_Forte_Battant`, `Porte_Chambre_Forte_Dormant`, `Porte_Chambre_Forte_Grille_Jour`, `Porte_Chambre_Forte_Mecanisme`, `SF_Levier_Support`, `Levier_Synchro`, `Levier_Voyant`, `Levier_Plaque_Avertissement`, `Sirene_Chambre_Forte`, `Sol_Chambre_Forte`.

À vérifier ou créer :
- **`Porte_Chambre_Forte_Battant` et `Porte_Chambre_Forte_Grille_Jour`** : origine sur la charnière. Elles resteront verrouillées tant que l'électricité n'est pas coupée.
- **`Porte_Chambre_Forte_Voyant`** : petite lampe ronde (3 cm) sur le dormant, côté couloir. Elle passe du rouge au vert quand la sécurité tombe.
- **`SF_Levier_Support`** joue le rôle du **boîtier de désactivation** (le garder et ne pas le renommer). Si c'est seulement un support, en faire un vrai boîtier métallique mural (environ 30 × 45 × 15 cm) d'où sort le levier.
- **`Levier_Synchro`** : origine sur l'axe de pivot, levier en position **haute** dans le fichier (Unity l'abaisse).
- **`Boitier_Desactivation_Etiquette`** : plaque d'environ 10 × 5 cm sur le **flanc** du boîtier, lisible quand on s'approche (Unity y affiche le code de coupure).
- **`Sirene_Chambre_Forte`** : objet séparé, si possible avec une partie transparente rouge (Unity la fera clignoter tant que l'alarme est active).

### 5. Le coffre et le diamant

Existant : `Coffre_Fort_Corps`, `Coffre_Fort_Porte`, `Coffre_Symbole_1` à `Coffre_Symbole_6`, `Chambre_Forte_Coffre_Central`, `Porte_Coffre_Central_Battant`, `Coffre_Central_Etagere_*`, `Coffre_Central_Sac_*`, `Coffre_Central_Valeurs_*`.

**Point à clarifier en premier :** l'Infiltré doit pouvoir **entrer à pied** dans le coffre. Regarde si `Coffre_Fort_*` et `Chambre_Forte_Coffre_Central` / `Porte_Coffre_Central_Battant` sont deux coffres différents ou le même.
- Le coffre à molette doit être **le coffre central, dans lequel on entre**. Sa porte (celle qui porte la molette) est `Coffre_Fort_Porte`, avec son origine sur la charnière.
- S'il y a deux coffres, garde les deux noms existants, mais mets la molette et les symboles sur la porte du coffre où l'on entre. **Indique dans ton compte rendu ce que tu as choisi.**

À créer ou modifier :
- **`Coffre_Molette`** : grosse molette ronde (environ 25 cm de diamètre) au centre de la porte, avec un **cran ou une flèche bien visible** sur son bord. Origine au centre, axe perpendiculaire à la porte. Elle doit être un objet séparé de la porte. Ne pas la parenter à la porte.
- **`Coffre_Symbole_1` à `Coffre_Symbole_6`** : 6 symboles en relief, **fixes sur la porte**, répartis en cercle autour de la molette (tous les 60°). Unity calcule seul l'angle de chacun. Ils doivent être lisibles et bien distincts, par exemple : lune, soleil, clé, étoile, couronne, œil. **Indique dans ton compte rendu quel symbole porte quel numéro.**
- **Intérieur du coffre** : un sol nommé **`Sol_Coffre_Central`**, des murs avec collisions `COL_`, une entrée d'au moins 0,9 × 2,0 m et une lumière (luminaire simple) pour qu'on voie le diamant.
- **`Diamant`** : gros diamant taillé (environ 15 cm), origine au centre, matériau bleu très clair, peu rugueux. Unity s'occupe de le faire briller.
- **`Diamant_Socle`** : colonne ou présentoir d'environ 1 m de haut au fond du coffre, sur lequel est posé le diamant, avec `COL_Diamant_Socle`.
- **`Diamant_Vitrine`** (facultatif) : cloche de verre au-dessus du diamant, objet séparé (Unity la soulève).

### 6. La sortie

- **`Zone_Sortie`** : plan horizontal d'environ 3 × 2 m, posé au sol **juste derrière la camionnette** (portes arrière `Camionnette_Porte_ArD` / `ArG`). Il sera rendu invisible : la partie est gagnée quand l'Infiltré y entre avec le diamant. Il doit être atteignable à pied depuis la sortie de la banque, sans obstacle (collisions des trottoirs et bordures comprises).

### 7. La camionnette (poste du Support)

Existant : `Camionnette_Racine` › `Camionnette_Visuel_LOD0` › `Bureau`, `Bureau_Clavier`, `Bureau_Souris`, `Chaise_Bureau`, `Ecran_Bas_1..3`, `Ecran_Haut_1..3`. **Ne pas déplacer la chaise ni les 6 écrans.**

Tout ce qui suit est enfant de `Camionnette_Visuel_LOD0` et doit être **à portée de main d'une personne assise sur `Chaise_Bureau`** : moins de 1 m du centre de l'assise, entre 0,7 et 1,3 m du sol. L'intérieur fait moins de 3 m : ne bloque ni les écrans existants ni la rotation de la chaise.

- **`Camionnette_Ordi`** : ordinateur portable ouvert ou petit écran + tour, sur le bureau, **sur le côté** pour ne pas cacher les écrans de surveillance.
- **`Camionnette_Ordi_Ecran`** : plan noir couvrant la dalle de l'ordinateur, face à la chaise (Unity y affiche l'interface où l'on tape le code de coupure).
- **`Camionnette_Bouton_Rouge_Socle`** : petit boîtier métallique (environ 12 × 12 × 6 cm), avec si possible un capot de sécurité relevé, posé **à gauche de la chaise** quand on regarde le bureau.
- **`Camionnette_Bouton_Rouge`** : gros bouton rouge (environ 7 cm de diamètre), objet séparé posé sur le socle, origine au centre de sa base (Unity l'enfonce quand on appuie).
- **`Camionnette_Manuel`** : un classeur ou un livret épais (format A5), posé sur le bureau ou sur une étagère proche. C'est le manuel de déchiffrage des fils ; Unity affiche ses pages en gros quand on le touche.
- **`Camionnette_Papier_Coffre`** : feuille de papier un peu froissée, **avec une grosse tache** (café ou huile) modélisée comme un petit disque marron légèrement en relief sur la feuille, posée sur le bureau. Unity affiche le contenu quand on la touche.

## Défauts d'export connus à corriger au passage (si possible)

- Les dalles extérieures ont leur origine au centre du monde au lieu du centre de la dalle : remets l'origine au centre de chaque dalle (« Origin to Geometry »).
- `Sol_Ville_Chaussee` / `COL_Sol_Chaussee` et `COL_Plafond_SS_02` ne sont pas percés là où passent la cage d'escalier et l'ascenseur : il faut les percer (ou les découper) pour que le joueur ne bute pas.
- La réserve (`Sol_Reserve_Archives`, `Porte_Reserve_Archives_Battant`) est inaccessible : vérifier que la porte donne bien sur un passage dégagé.

## Export

1. Fichier → Exporter → glTF 2.0 (`.glb`), avec **+Y en haut**, en incluant les objets **cachés aussi** (les fils coupés ne doivent pas être perdus) et les **propriétés personnalisées**, **sans** appliquer de modificateurs qui fusionneraient les objets.
2. Remplacer `Assets/Resources/carte_complete_enigmes.glb` dans le projet Unity.
3. Si des matériaux ont changé : lancer `Outils/extraire_couleurs_blend.py` (Blender en arrière-plan) pour mettre à jour `Assets/Editor/carte_couleurs.json`.

## Compte rendu attendu

À la fin, donne :
1. La liste des objets **créés**, **modifiés** (origine déplacée, géométrie changée) et **non trouvés**.
2. Pour le coffre : quel objet est la porte avec la molette, et le symbole porté par chaque `Coffre_Symbole_N`.
3. Ce qui reste à faire ou ce que tu n'as pas pu vérifier (collisions, passages, dimensions).
