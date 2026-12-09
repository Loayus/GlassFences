# GlassFences

Organiseur de bureau gratuit pour Windows 10 (22H2) et Windows 11, avec un style « Liquid Glass ».

Les fences sont des zones en verre posées sur le bureau. Chacune affiche le contenu d'un vrai dossier, reste sous toutes les fenêtres et survit à « Afficher le bureau » (Win + D).

## Fonctionnalités

- **Fences** : création, renommage, suppression, déplacement, redimensionnement, magnétisme (grille, bords de l'écran, autres fences).
- **Portails de dossiers** : contenu en direct, vraies icônes et miniatures, double-clic pour ouvrir, menu contextuel de l'Explorateur, glisser-déposer.
- **Repli** : un double-clic sur le titre enroule la fence ; elle se déroule au survol.
- **Tout masquer** : un double-clic sur une zone vide du bureau masque ou réaffiche les icônes et les fences. Les fences « Toujours visible » restent affichées.
- **Disposition sauvegardée** automatiquement, une par configuration d'écrans, avec la prise en charge du multi-écran et du DPI par écran.
- **Démarrage avec Windows** et **icône dans la zone de notification** : nouvelle fence, liste des fences, masquer tout, paramètres, quitter.
- **Style Liquid Glass** : fond d'écran flouté et saturé, reflet, liseré lumineux, ombre douce et animations à ressort.
  - Le verre suit le thème clair ou sombre, et la teinte est personnalisable.
  - Les fences respectent le réglage « Effets de transparence » de Windows.
- **Paramètres** : fenêtre en verre avec interrupteurs et aperçu en direct, dont la taille des icônes des fences.

GlassFences ne supprime **jamais** de fichier. Supprimer une fence ne supprime pas son dossier.

Le dossier d'une fence sur le Bureau contient ses fichiers : le supprimer met ces fichiers à la corbeille.

## Téléchargement

**[Télécharger GlassFences.exe](https://github.com/Loayus/GlassFences/releases/latest/download/GlassFences.exe)** (Windows 10 22H2 ou Windows 11, 64 bits, aucune installation)

- Ce lien donne toujours la dernière version. Elle est compilée et testée automatiquement à chaque mise à jour de la branche `main`.
- Les versions précédentes se trouvent dans les [releases](https://github.com/Loayus/GlassFences/releases).
- L'exécutable n'est pas signé. Au premier lancement, Windows SmartScreen peut afficher « Windows a protégé votre ordinateur » : cliquez sur « Informations complémentaires », puis sur « Exécuter quand même ».
- Placez l'exécutable dans un dossier stable, par exemple `%LocalAppData%\Programs\GlassFences`, avant d'activer le lancement au démarrage. Le démarrage pointe vers l'endroit d'où il a été lancé.
- L'exécutable ne se met pas à jour tout seul. Pour passer à une nouvelle version, quittez GlassFences depuis la zone de notification, remplacez le fichier, puis relancez-le. La configuration est conservée.

## Prérequis pour compiler

- Windows 10 22H2 ou Windows 11
- [SDK .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0)

## Compilation

Exécutable unique et autonome (aucune installation de .NET n'est nécessaire pour le lancer) :

```
dotnet publish src/GlassFences/GlassFences.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

L'exécutable est créé dans `src/GlassFences/bin/Release/net8.0-windows/win-x64/publish/GlassFences.exe`. Il est portable : copiez-le où vous voulez.

Pour lancer les tests :

```
dotnet test
```

## Utilisation

- **Créer une fence** : clic droit sur le bureau puis « Nouvelle fence ». Sous Windows 11, l'entrée se trouve dans « Afficher plus d'options ». « Nouvelle fence » se trouve aussi dans le menu de l'icône de la zone de notification, dans le menu d'une fence et en haut des paramètres.
  - Chaque nouvelle fence reçoit son propre dossier sur le Bureau, du même nom que la fence : ce que vous glissez dans la fence reste donc sur le Bureau, dans ce dossier. Les dossiers créés par les versions précédentes dans `%UserProfile%\GlassFences` y sont déplacés au lancement.
  - « Nouvelle fence depuis un dossier… » affiche un dossier existant.
- **Déplacer** : glissez la barre de titre. **Redimensionner** : glissez un bord ou un coin.
- **Renommer, changer de dossier, supprimer** : clic droit sur le titre d'une fence.
- **Enrouler** : double-clic sur le titre.
- **Tout masquer** : double-clic sur une zone vide du bureau, ou « Masquer tout » dans la zone de notification.
- **Paramètres** : depuis la zone de notification, le menu d'une fence, ou en relançant `GlassFences.exe` alors qu'il tourne déjà.

Avant de supprimer l'exécutable, désactivez « Lancer au démarrage de Windows » dans les paramètres pour retirer l'entrée de démarrage.

### Options de ligne de commande

| Option | Effet |
|---|---|
| `--new-fence` | Crée une fence (envoyé à l'instance déjà lancée) |
| `--settings` | Ouvre les paramètres |
| `--config-dir <dossier>` | Utilise un autre dossier de configuration (instance de test, sans effet sur le vrai bureau) |

## Configuration

La configuration est enregistrée dans `%AppData%\GlassFences\config.json`. Elle est écrite de façon atomique, et la version précédente est conservée dans `config.json.bak`.

Un exemple commenté se trouve dans [docs/config.example.json](docs/config.example.json). Pour les clés de disposition, l'écran principal est toujours en `0,0`.

| Clé | Rôle |
|---|---|
| `settings.appearance` | `system`, `light` ou `dark` |
| `settings.glassTint` | `accent` (couleur d'accentuation de Windows), `#RRGGBB`, ou absent pour un verre neutre |
| `settings.glassOpacity` | Opacité de la teinte, de 0 à 1 ; absent = automatique |
| `settings.iconSize` | Taille des icônes dans les fences, de 24 à 96 (48 par défaut) |
| `settings.fencesRootFolder` | Dossier parent des dossiers créés pour les nouvelles fences ; absent = le Bureau |
| `fences[].folderPath` | Dossier affiché par la fence |
| `layouts` | Position et taille de chaque fence en pixels physiques, une disposition par configuration d'écrans (`LxH@X,Y*échelle`, séparées par `\|`) |

## Choix techniques

- C# / .NET 8 / WPF, Per-Monitor DPI v2.
- Paquets NuGet open source : CommunityToolkit.Mvvm et H.NotifyIcon.Wpf.
- **Verre des fences** : les fences sont toujours posées sur le fond d'écran. Elles affichent donc une copie floutée (environ 32 px) et saturée du fond d'écran, calculée une fois par changement.
  - Cela permet des coins arrondis, une ombre douce et la saturation, ce que le flou natif de DWM ne permet pas sur une fenêtre attachée au bureau.
  - Les boîtes de dialogue et les paramètres utilisent le flou acrylique de Windows 11.
