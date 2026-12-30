# 🫧 AxoPet (v6.0 — macOS & Windows)

**AxoPet** est une application native ultra-légère pour **macOS** (Swift/AppKit/SwiftUI) et **Windows 10/11** (C#/.NET 8 WPF) qui fait vivre un adorable **axolotl en pixel art** directement sur ton écran. Il nage librement au-dessus de tes fenêtres sans jamais te gêner, réagit à tes interactions et à tes applications actives, t'accompagne en mode Focus Pomodoro et possède son propre système de races (Bestiaire), d'économie et de cosmétiques.

---

## 📥 Télécharger et lancer AxoPet

### 🪟 Sur Windows (10 / 11 — 64 bits)

1. **Télécharger l'application :**
   - Va dans la section **Releases** du dépôt (ou dans l'onglet **Actions** → dernier build **Build AxoPet (Windows)** → **Artifacts**).
   - Télécharge **`AxoPet-Windows-Portable.zip`** *(recommandé : autonome, aucun logiciel à installer)*.
     - *(Optionnel : `AxoPet-Windows-Light.zip` est plus léger, mais nécessite [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).)*
2. **Extraire l'archive :**
   - Décompresse le `.zip` où tu veux (ex. sur ton Bureau ou dans `C:\Users\TonNom\AxoPet\`).
   - Tu obtiens **un seul fichier unique et propre : `AxoPet.exe`** (tous les sprites, icônes, bruitages et bibliothèques sont directement intégrés dedans, aucun fichier `.dll` ni dossier externe requis !).
3. **Premier lancement :**
   - Double-clique sur **`AxoPet.exe`**.
   - Si Windows affiche l'avertissement *« Windows a protégé votre ordinateur »* (application indépendante non signée commercialement) : clique sur **Informations complémentaires** puis **Exécuter quand même**.
4. **Utiliser AxoPet au quotidien :**
   - Ton axolotl apparaît immédiatement sur l'écran et une petite icône rose apparaît dans la **zone de notification** en bas à droite (clique sur la flèche `^` près de l'horloge si besoin).
   - **Clic gauche** sur l'icône (ou `Ctrl + Alt + A`) : ouvrir / fermer le panneau de contrôle.
   - **Clic droit** sur l'icône ou sur l'axolotl : menu rapide et bouton **Quitter AxoPet**.
   - Tes données et cosmétiques sont sauvegardés automatiquement dans `%APPDATA%\AxoPet\settings.json`.
   - *(Optionnel — Lancer au démarrage de Windows :)* appuie sur `Win + R`, tape `shell:startup`, puis place un **raccourci** vers `AxoPet.exe` dans le dossier qui s'ouvre.

---

### 🍎 Sur macOS (13 Ventura ou supérieur)

1. **Télécharger l'application :**
   - Va dans la section **Releases** du dépôt (ou dans l'onglet **Actions** → dernier build **Build AxoPet (macOS)** → **Artifacts**).
   - Télécharge **`AxoPet-macOS.zip`** et double-clique dessus pour le décompresser.
   - *(Tu peux aussi la compiler en 10 secondes sur ton Mac — voir la section [Compiler depuis les sources](#️-compiler-depuis-les-sources).)*
2. **Installer :**
   - Glisse **`AxoPet.app`** dans ton dossier **Applications**.
3. **Premier lancement (sécurité Gatekeeper) :**
   - Comme l'application est gratuite et non notarisée via un compte Apple Developer payant (99 $/an), macOS affiche au premier lancement *« AxoPet est endommagé et ne peut pas être ouvert »* ou *« développeur non vérifié »* (c'est l'attribut de quarantaine automatique appliqué à tout `.app` téléchargé depuis Internet).
   - **Solution rapide (1 seule fois) :** ouvre le **Terminal** et exécute :
     ```bash
     xattr -cr /Applications/AxoPet.app
     open /Applications/AxoPet.app
     ```
   - *(Tu peux aussi essayer **Clic droit** sur `AxoPet.app` → **Ouvrir** → **Ouvrir** sur macOS Ventura/Sonoma.)*
4. **Utiliser AxoPet au quotidien :**
   - Ton axolotl nage immédiatement sur ton écran et son icône apparaît dans la **barre de menus** en haut à droite.
   - **Clic** sur l'icône (ou `⌃⌥ A`) : ouvrir / fermer le panneau de contrôle.
   - **Clic droit** sur l'axolotl : menu rapide et bouton **Quitter AxoPet**.
   - *(Optionnel — Lancer au démarrage du Mac :)* **Réglages Système → Général → Ouverture → Ouvrir avec la session** → clique sur **`+`** et choisis `AxoPet.app`.

---

## ✨ Fonctionnalités

### 🌊 Vie autonome & multi-écran
- **Nage naturelle en pixel art** (sprites et animations créés sous Krita) : nage fluide en 8 frames, transition repos ↔ nage, vrai demi-tour en 3 frames (sans retournement plat) et clignement des yeux.
- **Multi-écran intelligent** : reste principalement sur ton écran principal et rend occasionnellement visite à ton écran secondaire (~toutes les 10 minutes) avec une animation de **Coucou 👋** au passage de la bordure avant de revenir tout seul.
- **Mode *Rester sur les bords*** : l'axolotl longe le périmètre de l'écran pour laisser le centre 100 % libre pendant que tu travailles.
- **Mode *Minimaliste (Zen)*** : coupe les distractions (bulles, sieste auto, coucous, réactions aux applis, soins/âge, hydratation, micro-animations de cosmétiques) et ralentit sa nage pour une présence apaisante.
- **Mode *Économie d'énergie 🔋*** : préserve un maximum la batterie sur MacBook (`15 FPS` actif / `8 FPS` calme, large *Timer Coalescing*, coupe les particules d'aura et le squash-and-stretch) tout en **gardant actives** sa nage normale, son humeur, ses soins et sa croissance !

### 💖 Interactions directes & mini-jeux
- **Caresser** : passe la souris sur l'axolotl pour le caresser et faire apparaître des petits cœurs.
- **Attraper & déplacer** : clique-glisse l'axolotl (ou son œuf !) partout sur ton ou tes écrans.
- **Double-clic** : déclenche un petit looping joyeux.
- **Éclater la bulle de sieste** : lorsqu'il dort dans sa bulle (siestes courtes de 2 min max), passer la souris dessus fait éclater la bulle avec un léger bruit et le réveille doucement.
- **Nourrir (crevettes)** : lance des crevettes qu'il poursuit et croque (`3 🐚`).
- **Mini-jeux** : **Perle rebondissante** à poursuivre et **Pluie de bulles** à éclater avec suivi du score et du meilleur combo.

### ⏱️ Productivité & intégration macOS
- **Mode Focus (Pomodoro)** : presets `15m` / `25m` / `50m` ou **durée personnalisée** (`1–180 min`), minuteur discret dans la barre de menus macOS. En Focus, l'axolotl va se poser dans un coin pour lire un livre ; en **Pause ☕**, il se détend avec une tasse fumante.
- **Rappels d'hydratation** : intervalles réglables (`30m`, `1h`, `2h`) avec bulle cliquable et bruit d'eau.
- **Réactions aux applis actives (V6)** *(optionnel, 100 % local, aucune permission requise)* : selon l'application au premier plan (`NSWorkspace`), l'axolotl joue occasionnellement une animation dédiée :
  - **🎮 Jeu vidéo** : assis face à toi avec une manette entre les pattes.
  - **💻 Code / Terminal** : assis face à toi derrière un mini PC portable.
  - **📖 Lecture / Web / Notes** : lit tranquillement un livre.
  - **🎵 Musique / Vidéo** : petits écouteurs pastel, yeux heureux `^ ^` et notes `♪`.
  - **🎨 Créatif / Dessin** : debout sur ses 2 pattes devant un chevalet en train de peindre sur une toile.

### 🧬 Personnalités, Cycle de vie & Bestiaire (10 races)
- **Humeur & soin (optionnel)** : 5 personnalités (*Curieux, Joueur, Rêveur, Gourmand, Câlin*) influençant son comportement, avec jauges de faim et d'humeur et expressions faciales dédiées.
- **Âge & croissance (optionnel)** : éclot d'un **Œuf** (< 1 min), puis grandit aléatoirement entre 1 h et 2 h par stade (*Bébé → Jeune → Adulte → Sage* avec petite couronne dorée) avant de rejoindre joyeusement le **Lagon Étoilé** et de laisser un nouvel œuf (Génération +1).
- **Bestiaire persistant (10 races)** réparties en 3 raretés (tirage pondéré 65 % Commun / 27 % Rare / 8 % Légendaire) :
  - **Commun (5)** : *Rose Classique* (race de départ), *Doré Soleil*, *Lagon Menthe*, *Perle Blanche*, *Obsidienne*.
  - **Rare (3)** : *Cerisier Sakura*, *Corail Aurore*, *Cristal Glacé*.
  - **Légendaire (2)** : *Nébuleuse Galactique*, *Phénix Solaire* (avec aura scintillante).

### 🛍️ Économie (`🐚 Coquillages`) & Boutique (14 cosmétiques)
- **Gains équilibrés anti-spam** :
  - Revenu passif doux (`+1 🐚` toutes les 2 min).
  - Récompenses proportionnelles en nourrissant et en caressant (**strictement `0 🐚`** si la barre est déjà à 100 %).
  - Primes de découverte du Bestiaire (`+35 🐚` Commun, `+90 🐚` Rare, `+220 🐚` Légendaire, et bonus unique `+300 🐚` à 10/10).
- **14 cosmétiques pixel art (Commun, Rare, Légendaire)** répartis en **4 catégories exclusives** combinables simultanément sans chevauchement et adaptées dynamiquement à chaque animation :
  - **Chapeaux (4)** : *Feuille de Lotus*, *Béret d'Artiste*, *Chapeau de Mage*, *Couronne Astrale*.
  - **Visage (4)** : *Lunettes Rondes*, *Moustache Chic*, *Lunettes Star*, *Masque Astral*.
  - **Colliers (4)** : *Collier Coquillage*, *Nœud Papillon*, *Pendentif Saphir*, *Amulette Solaire*.
  - **Auras / Dos (2)** : *Ailes de Fée* (rendues derrière les branchies sur le dos), *Aura Stellaire*.

### 🔊 Audio, UI discrète & personnalisation
- **17 bruitages cozy** synthétisés via MJSFX (bulles, crunch crevette, caresses, achats, équipement, éclosion, rare/légendaire, eau, éclatement de bulle de sieste…), désactivables dans les Réglages.
- **Panneau flottant déplaçable** accessible depuis l'icône de la barre de menus (ou clic droit sur l'axolotl) avec 5 onglets icônes pixel art (*Jeux, Focus, Boutique, Bestiaire, Réglages*), **zoom d'interface réglable (`85 %`, `100 %`, `115 %`, `130 %`)**, portrait live avec tes cosmétiques, nom personnalisable de ton axolotl, mode clic-traversant et bouton *Repartir à zéro*.
- **Labo de test dissimulé** : clique sur `v6.0` en bas des Réglages (ou double-clique sur le portrait de l'axolotl dans l'en-tête) pour ouvrir le panneau Labo et tester toutes les animations, humeurs, stades de vie, races et cosmétiques.
- **Raccourcis clavier globaux sans conflit (`⌃⌥` sur macOS · `Ctrl+Alt` sur Windows)** *(0 % CPU, Carbon HIToolbox / Win32 `RegisterHotKey`, zéro permission requise, désactivables dans les Réglages + fenêtre flottante dédiée)* :
  - `⌃⌥ A` / `Ctrl+Alt+A` : Ouvrir / Fermer le panneau · `⌃⌥ F` / `Ctrl+Alt+F` : Nourrir (`3 🐚`) · `⌃⌥ P` / `Ctrl+Alt+P` : Focus Pomodoro · `⌃⌥ C` / `Ctrl+Alt+C` : Clic-traversant · `⌃⌥ B` / `Ctrl+Alt+B` : Rester sur les bords · `⌃⌥ Z` / `Ctrl+Alt+Z` : Mode Zen · `⌃⌥ H` / `Ctrl+Alt+H` : Afficher / Cacher l'axolotl.

---

## ⚡ Optimisations & Légèreté

AxoPet est écrit **100 % nativement** sans aucune dépendance externe (Swift/AppKit sur macOS, C#/.NET 8 WPF sur Windows) :
- **Rendu *dirty-rect* + *skip-if-unchanged*** : seul le petit rectangle modifié autour de l'axolotl est redessiné (`0 % GPU` sur les écrans secondaires vides et sur les ticks sans changement visuel).
- **FPS adaptatif (`60 Hz` actif ↔ `20 Hz` calme)**, pause totale si l'axolotl est caché, et **mise en pause automatique lors de la veille / écran verrouillé / économiseur d'écran** (0 % CPU, 0 bruitage, faim/humeur/croissance/Pomodoro/hydratation/monnaie figés jusqu'au réveil).
- **Timer Coalescing** + timer productivité 1 Hz arrêté lorsqu'il est inactif.
- **Zéro écriture disque à 60 Hz** (sauvegarde groupée des préférences) et **cache audio/sprites borné en RAM**.

---

## 🛠️ Compiler depuis les sources

### 🍎 macOS (13 Ventura ou supérieur)
Prérequis : **Command Line Tools Xcode** (`xcode-select --install`)

```bash
git clone https://github.com/evanquaire/AxoPet.git
cd AxoPet

# Compiler le bundle AxoPet.app (Release optimisée -O -whole-module-optimization)
./scripts/build_app.sh

# Lancer l'application
open AxoPet.app
```

### 🪟 Windows (10 / 11 — 64 bits)
Prérequis : **[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)**

```powershell
git clone https://github.com/evanquaire/AxoPet.git
cd AxoPet

# Version portable autonome (recommandée, zéro prérequis sur le PC cible)
.\Windows\build_windows.ps1 -SelfContained

# Ou version légère (nécessite .NET 8 Desktop Runtime)
.\Windows\build_windows.ps1
```

L'exécutable prêt à lancer est généré dans `Windows\dist\AxoPet-Windows-Portable\AxoPet.exe` (ou `Windows\dist\AxoPet-Windows\AxoPet.exe`).

> **Builds automatiques GitHub Actions :**  
> Les workflows [.github/workflows/build-windows.yml](.github/workflows/build-windows.yml) et [.github/workflows/build-macos.yml](.github/workflows/build-macos.yml) compilent automatiquement `AxoPet.exe` et `AxoPet.app` à chaque mise à jour (ou manuellement via **Actions → Run workflow**).

---

## 📁 Structure du projet

```text
Screen_pet/
├── LICENSE                       # Licence MIT
├── Package.swift                 # Métadonnées Swift Package (macOS 13+)
├── README.md                     # Documentation du projet
├── .github/workflows/
│   ├── build-macos.yml           # CI GitHub Actions : génère AxoPet.app automatiquement
│   └── build-windows.yml         # CI GitHub Actions : génère AxoPet.exe automatiquement
├── scripts/
│   └── build_app.sh              # Script de compilation release & packaging macOS (.app)
├── Sources/AxoPet/               # Version native macOS (Swift / AppKit / SwiftUI)
│   ├── main.swift                # Point d'entrée NSApplication
│   ├── AppDelegate.swift         # Barre de menus, multi-écran, boucle adaptative, NSWorkspace
│   ├── PetModels.swift           # États, races, cosmétiques, économie, activités, UserDefaults
│   ├── PetSimulation.swift       # Physique, IA autonome, soins, croissance, bestiaire, économie
│   ├── PetOverlayWindow.swift    # Fenêtres transparentes, clic-traversant, rendu dirty-rect & cosmétiques
│   ├── PetControlPopover.swift   # Panneau flottant déplaçable (5 onglets) & panneau Labo
│   ├── PixelArtRenderer.swift    # Chargement spritesheets Krita, remapping des 10 morphs & particules
│   ├── HotKeyManager.swift       # Raccourcis clavier globaux natifs Carbon (⌃⌥, 0 % CPU)
│   └── SoundManager.swift        # Gestionnaire audio léger avec cache mémoire & cooldowns
├── Windows/                      # Version native Windows 10/11 (C# / .NET 8 WPF, 0 dépendance)
│   ├── AxoPet.csproj             # Projet .NET 8 WPF partageant ../assets/
│   ├── app.manifest              # Support PerMonitorV2 HiDPI
│   ├── build_windows.ps1         # Script PowerShell de build Release / Portable
│   ├── App.xaml / App.xaml.cs    # System Tray, multi-écran, boucle adaptative, veille/verrouillage
│   ├── Models/PetModels.cs       # Modèles complets, classifieur .exe V6, sauvegarde JSON (%APPDATA%)
│   ├── Services/
│   │   ├── Win32Native.cs        # P/Invoke click-through, DPI, GetForegroundWindow, Lock/Screensaver
│   │   ├── HotKeyManager.cs      # Raccourcis globaux Win32 RegisterHotKey (Ctrl+Alt, 0 % CPU)
│   │   ├── SoundManager.cs       # Audio WPF MediaPlayer avec cooldowns & suspension veille
│   │   └── PixelArtLibrary.cs    # Spritesheets Krita, remapping 10 morphs, particules & icône Tray
│   ├── Simulation/
│   │   └── PetSimulation.cs      # Moteur autonome complet adapté aux coordonnées Windows (Y-down)
│   └── Views/
│       ├── PetOverlayWindow.cs   # Fenêtre transparente always-on-top, cosmétiques 2 couches, NearestNeighbor
│       ├── UiTheme.cs            # Thème prune/rose & composants vectoriels natifs
│       ├── ControlPanelWindow.cs # Panneau flottant déplaçable (5 onglets, zoom 85%–130%)
│       ├── LaboWindow.cs         # Panneau Labo de test complet
│       └── ShortcutsWindow.cs    # Fenêtre flottante des raccourcis clavier
├── assets/                       # Assets partagés macOS & Windows (source unique de vérité)
│   ├── *.kra                     # Fichiers sources Krita (sprites, activités, cosmétiques, icônes)
│   ├── axolotl_spritesheet.png   # 42 frames de base (48×32)
│   ├── activities_spritesheet.png# 10 frames activités PC (V6) + éclatement bulle de sieste (48×32)
│   ├── cosmetics.png             # 14 cosmétiques alignés (48×32)
│   ├── nav_icons.png             # 5 icônes de navigation (16×16)
│   ├── ui_icons.png              # 8 icônes d'actions UI (16×16)
│   └── sfx/*.wav                 # 17 bruitages WAV (MJSFX)
└── AxoPet.app                    # Application macOS prête à lancer
```
