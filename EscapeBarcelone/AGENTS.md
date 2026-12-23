# Escape Barcelone : consignes pour l’assistant IA

## Le projet
Jeu éducatif pour apprendre l’espagnol et découvrir la culture espagnole, sous la
forme d’un escape game point and click en 2D autour de Barcelone. On joue Julen, sur les
traces de son ami Mathis Rogeot, de salle en salle (Room1 à Room4), avec des
mini-jeux. Textes en français et en espagnol. Unity 6 (6000.4), URP 2D.
- TODO (à compléter par Julen) : âge et niveau d’espagnol visés, plateforme finale, règle de choix
  entre français et espagnol.

## Outils
- Le serveur MCP Unity (`unity-editor-mcp`, package `com.unity.pipeline`) est
  branché : utilise-le pour inspecter les scènes, lire la console et tester en
  mode Play plutôt que de deviner l’état de l’éditeur.
- Menu Tools > Escape Barcelone : lancer Play via Bootstrap, vérifier les
  identifiants persistants.

## Organisation
- `Assets/01_Scenes` : `Bootstrap` (systèmes communs, toujours chargée) et
  `Rooms/` (chargées une par une, en additif).
- `Assets/02_Scripts` : code. `Assets/03_Data` : dialogues, tutos, mini-jeux.
- `Assets/04_Sprites`, `05_Shaders`, `06_Audio`, `07_Prefabs`, `08_Animations`.

## Architecture à respecter
- Les systèmes de Bootstrap s’enregistrent dans `ServiceLocator` (`Get` si le
  service est attendu, `TryGet` s’il est optionnel).
- Une salle et Bootstrap ne se référencent pas directement dans l’inspecteur :
  passer par `ServiceLocator` ou un identifiant (ex. `BookLink` / `BookLinkTarget`).
- Se désabonner des événements de Bootstrap quand un objet de salle est détruit.
- L’état à garder entre les salles va dans `WorldState`. Il n’y a pas encore de
  sauvegarde sur disque.
- Les objets dont l’état est retenu ont un `PersistentGuid` unique. Attention
  aux doublons après un Ctrl+D.
- `StoryFlag` : ne jamais changer ni réutiliser une valeur existante, les scènes
  enregistrent des nombres.
- Les changements de salle passent par `RoomTransitionManager`, les gros plans
  par `InspectionHandler`, le blocage des entrées par `CutsceneDirector`.
- Un mini-jeu dans un gros plan hérite de `MiniGame`. Son `Start` s’exécute
  pendant le zoom d’ouverture : utiliser des positions et tailles locales, pas
  des mesures à l’écran.
- Dialogues, tutos et contenu des mini-jeux vont dans des ScriptableObjects
  (`03_Data`), pas en dur dans le code.

## Contenu
- Le but est d’apprendre : chaque énigme ou mini-jeu doit faire pratiquer
  l’espagnol ou faire découvrir un élément de culture.
- L’espagnol doit être correct (accents, ñ, ¿ ?, ¡ !, accords). Signaler les fautes
  repérées dans les textes, en espagnol comme en français, sans les corriger
  sans accord : certaines peuvent être voulues.
- Le projet contient des placeholders (dossier `Placeholders`, musique et images
  d’EarthBound) et des éléments pas encore utilisés : ne pas les supprimer ni
  les signaler comme des bugs. À remplacer avant toute diffusion.
- Ne pas supprimer ni modifier d’images ou de sons sans demande explicite.
- Ne pas inventer de faits sur la langue, Barcelone ou l’Espagne : le joueur les
  retiendra. En cas de doute, vérifier ou demander.

## Façon de travailler
- Répondre en français, simplement. Commentaires du code en français.
- Travailler sur une branche créée depuis `dev`, jamais directement sur `main`.
  Petits commits clairs, un sujet par commit.
- Projet solo : pas de pull request, la branche est fusionnée directement dans `dev`
  quand Julen le demande.
- Dire ce qui va être changé avant une modification importante, et ne pas
  élargir la demande sans accord.
- Avant de déclarer une tâche finie : attendre la fin de la compilation,
  vérifier la console, tester la scène concernée en mode Play, puis résumer ce
  qui a changé.
