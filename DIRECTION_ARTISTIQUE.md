# Direction artistique — Le Cœur de Pierre : Les Quatre Éclats

## L'idée
Un Cœur de pierre s'est brisé en quatre éclats. Chaque champion en garde un, et son monde
s'infiltre dans la pierre : le cloître d'Arthur, la scène de Joao, l'arcade de Rami, la station de Johann.

**Le socle commun** : la pierre sombre (basalte bleu-noir), l'or gravé et la lumière de lune.
**La signature de chaque champion** : sa couleur, sa matière et sa lumière, qui envahissent ce socle.

## Le socle commun (menu et tous les plateaux)
| Élément | Choix |
|---|---|
| Matière | Pierre sombre texturée, biseaux, ombres internes |
| Ornement | Filets d'or doubles, losanges aux angles, gravures runiques |
| Lumière | Rayons de lune venus d'en haut, vignettage, poussière en suspension |
| Emblème | Le Cœur de pierre fissuré : ses 4 fissures prennent la couleur des 4 champions |
| Titres | Capitales gravées (Perpetua Titling, sinon Castellar, Constantia), dégradé or, ombre portée |
| Texte | Constantia / Palatino pour les phrases, Segoe UI Semibold pour les petites étiquettes |
| Mouvement | Tout glisse avec un amorti (jamais de saut sec), rebonds courts sur les clics |

## Les quatre plateaux
| Champion | Monde | Couleurs | Matière des cases | Vie du décor |
|---|---|---|---|---|
| Arthur | Cloître gothique envahi par le lierre | Or ancien, mousse, turquoise de Lily | Niches de pierre à filet d'or | Rayons de vitrail, rosace qui respire, bougies, poussière |
| Joao | Scène punk, fonte et amplis | Magenta néon, acier, ambre des projecteurs | Plaques d'acier rivetées, néon sous la case | Projecteurs qui balaient, égaliseur qui pulse, étincelles, fumée |
| Rami | Salle d'arcade rétro | Or des néons, vert billard, violet moquette | Cadres pixelisés à angles en escalier | Ampoules de fronton qui défilent, étoiles en pixels, lignes de balayage |
| Johann | Station cyberpunk | Cyan, violet, rose glitch | Cadres techniques biseautés à crochets | Pluie de données, ligne de scan, circuits, glitchs |

## Ajouter un champion
1. Créer une classe de thème dans `Assets/Game/Scripts/Art/Themes/` (copier `StoneTheme.cs` comme point de départ) :
   couleurs, forme de fenêtre des portraits, fond peint (`PaintBackground`), cadres (`FramePixel`, `EmptyPixel`), décor animé (`Decorate`).
2. L'ajouter au registre `BoardThemes` en bas de `Assets/Game/Scripts/Art/BoardTheme.cs`, avec la clé du champion (`ChampionDef.Key`).
3. Dans Unity : menu **Le Cœur de Pierre > Peindre les plateaux et le menu** pour cuire le fond en haute définition.
4. Sans entrée dans le registre, le champion reçoit automatiquement un plateau de pierre à ses couleurs du catalogue.
