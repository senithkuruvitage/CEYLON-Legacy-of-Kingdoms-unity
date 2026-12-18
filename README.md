<div align="center">

# CEYLON: Legacy of Kingdoms

### Build a kingdom. Lead a civilization. Preserve a legacy.

**A Sri Lankan historical real-time strategy and immersive world simulation game.**

Developed independently by **Senith Kuruvitage** 🇱🇰

[![Unity](https://img.shields.io/badge/Unity-6-222222?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/)
[![C%23](https://img.shields.io/badge/C%23-Gameplay-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![URP](https://img.shields.io/badge/Rendering-URP-315A73?style=for-the-badge)](https://unity.com/)
[![Blender](https://img.shields.io/badge/Blender-3D%20Assets-E87D0D?style=for-the-badge&logo=blender&logoColor=white)](https://www.blender.org/)
[![Status](https://img.shields.io/badge/Status-In%20Development-B88A3B?style=for-the-badge)](#development-status)

[Overview](#overview) • [Gameplay](#gameplay) • [Architecture](#project-architecture) • [Getting Started](#getting-started) • [Roadmap](#roadmap)

</div>

---

## Overview

**CEYLON: Legacy of Kingdoms** is an independently developed historical game inspired by the kingdoms, landscapes, architectural heritage and cultural traditions of Sri Lanka.

The project combines real-time strategy with direct, first-person exploration. Players can establish settlements, manage resources, direct villagers, construct buildings, develop their kingdoms and experience their civilization from ground level rather than exclusively through an overhead strategy camera.

The long-term vision is a living historical world that connects civilization building, governance, economic development, military strategy and cultural heritage.

> **Development notice:** This is a work-in-progress Unity project, not a finished commercial release. Some features are prototypes, and the complete historical campaign, simulation depth, localization coverage and performance targets remain under development.

## Game at a Glance

| | |
|---|---|
| **Title** | CEYLON: Legacy of Kingdoms |
| **Genre** | Historical RTS · Civilization Building · Immersive Exploration |
| **Setting** | Historical Sri Lanka, with planned progression across multiple periods |
| **Platform** | PC; desktop development and testing |
| **Engine** | Unity 6 · Universal Render Pipeline |
| **Programming** | C# |
| **Asset Development** | Blender · Procedural mesh generation · Python |
| **Perspective** | Overhead RTS and first-person player view |
| **Languages** | English, Sinhala and Tamil — localization foundation; full translation planned |
| **Development** | Independent / solo game development |

## Gameplay

| System | Current development scope |
|---|---|
| **Free Kingdom** | Configurable settlement setup and a playable strategy-world prototype |
| **Resource management** | Gathering wood, food, gold and stone; inventory and resource delivery |
| **Villagers** | Unit selection, movement, gathering, professions and construction assignments |
| **Construction** | Categorized build menu, placement checks, rotation and builder-driven progress |
| **Agriculture** | Rice paddy preparation, growth and harvesting prototype |
| **Military** | Troop and defensive building prototypes, local camps and raid behavior |
| **Progression** | Settlement development and age-based progression foundation |
| **Exploration** | First-person player avatar, movement, running, jumping and mouse look |
| **World simulation** | Terrain, water, vegetation, day/night lighting and night torches |
| **Heritage architecture** | Temple and Polonnaruwa Vatadageya models, stone details and exploration geometry |

### Two perspectives. One kingdom.

**Strategy View:** oversee resources, select units, place structures and manage the settlement.

**Player View:** walk through the world at human scale, explore accessible buildings, approach monuments and experience the environment from ground level. Switch between perspectives without leaving the current kingdom.

### World and Environment

- Geographic terrain foundation and dry-zone inspired ground materials
- Procedural vegetation, terrain blending and resource locations
- Water systems and environmental geometry
- Morning, daytime, evening and night lighting
- Night-time torches, moon and stars
- Detailed architectural materials and separate physical collision geometry

Environmental systems are being refined for visual quality and practical desktop performance.

### Sri Lankan Heritage

CEYLON emphasizes the identity of Sri Lankan architecture rather than a generic medieval setting. The current asset-development work includes:

- Traditional timber and clay dwellings with thatched roofs
- Watchtowers, walls, gates and agricultural structures
- Buddhist temple and stupa models
- A meter-scale, roofless Polonnaruwa Vatadageya interpretation, with two circular platforms, four Buddha statues, ancient stone columns and four upper entrances
- Stone paving, moonstones, guardstones, stairways and brick enclosure details

The heritage assets are reference-inspired original models, not verified archaeological surveys or photogrammetric replicas. Historical interpretation, respectful representation and visual research will continue throughout development.

## Game Modes

| Mode | Direction |
|---|---|
| **Free Kingdom** | **Active prototype.** Begin a settlement and expand through resource gathering, construction and strategic management. |
| **Historical Campaign** | **Planned / foundation.** Progress through historical scenarios inspired by Sri Lankan kingdoms, leaders and events. |

### Historical Campaign Vision

The intended campaign scope spans early settlements, major ancient and medieval kingdoms, colonial periods and modern milestones. Planned chapters include Tambapanni, Upatissagama, Anuradhapura, Polonnaruwa, Dambadeniya, Yapahuwa, Kurunegala, Gampola, Kotte, Sitawaka and Kandy, followed by later historical periods.

Campaign content will be researched and developed progressively. These are intended scenarios, not a claim that all campaigns are currently playable.

## Technology Stack

| Technology | Purpose |
|---|---|
| Unity 6 | Game engine and editor |
| Universal Render Pipeline (URP) | Real-time rendering, lighting and materials |
| C# | Gameplay, systems, UI controllers and procedural geometry |
| Unity Input System | Player and strategy input |
| Unity Terrain | Terrain rendering and world foundation |
| Unity AI Navigation | Navigation package and future navigation development |
| Unity Localization | Multilingual architecture |
| Blender | Editable 3D assets and architectural modeling |
| Python | Asset generation, textures and development tools |
| Git / Git LFS | Source control and large asset management where configured |

## Project Architecture

The project is organized around modular gameplay and presentation systems. The following is a representative layout of the current project source:

```text
CEYLON-Legacy-of-Kingdoms/
├── Assets/
│   └── _CEYLON/
│       ├── Campaigns/         # Historical campaign foundations
│       ├── Core/              # Bootstrap, events, game modes and managers
│       ├── Editor/            # Unity editor tools and generators
│       ├── Gameplay/
│       │   └── FreeKingdom/
│       │       ├── Bootstrap/
│       │       ├── Camera/
│       │       ├── Configuration/
│       │       ├── Settlement/
│       │       └── World/
│       ├── Localization/
│       ├── Resources/         # Runtime assets, shaders, meshes and textures
│       ├── SaveSystem/
│       ├── Settings/
│       ├── Tests/
│       ├── UI/
│       │   ├── MainMenu/
│       │   ├── GameModes/
│       │   ├── Gameplay/
│       │   ├── HistoricalAtlas/
│       │   └── Settings/
│       └── World/             # Vegetation and world components
├── Packages/
├── ProjectSettings/
└── README.md
```

### Runtime Structure

```mermaid
flowchart TD
    A["Main Menu and Game Setup"] --> B["Free Kingdom Session"]
    B --> C["World Foundation"]
    C --> D["Terrain, Water and Vegetation"]
    C --> E["Initial Settlement"]
    C --> F["Day and Night Cycle"]
    E --> G["Inventory and Resource Gathering"]
    E --> H["Construction and Building Catalog"]
    E --> I["Villagers and Unit Control"]
    E --> J["Military and Kingdom Progression"]
    H --> K["Architectural Meshes and Colliders"]
    I --> L["RTS Camera and Player View"]
    G --> M["Gameplay HUD"]
    J --> M
    H --> M
```

## Getting Started

### Requirements

- Unity Hub
- Unity Editor version recorded in `ProjectSettings/ProjectVersion.txt` (current reviewed snapshot: `6000.7.0f1`)
- Git
- Git LFS, if the checked-out repository uses LFS-tracked assets
- Blender is optional for editing source assets

### Installation

For authorized contributors with repository access:

```bash
git clone https://github.com/senithkuruvitage/CEYLON-Legacy-of-Kingdoms-unity.git
cd CEYLON-Legacy-of-Kingdoms-unity
```

If the project uses Git LFS, run:

```bash
git lfs install
git lfs pull
```

1. Open Unity Hub and add the cloned project directory.
2. Select the Unity version specified in `ProjectSettings/ProjectVersion.txt`.
3. Open the project and wait for package resolution, shader compilation and asset import.
4. Open the main menu scene, if already present. The project's editor generator is available at **CEYLON → UI → Generate Main Menu Scene** when a menu scene needs to be generated. Back up any existing customized scene before using the generator.
5. Ensure the Free Kingdom world scene is included in the project's build scene list, then enter Play Mode.
6. Use the game menu to configure and launch a Free Kingdom session.

## Controls

| Key / Input | RTS View |
|---|---|
| W, A, S, D / Arrow keys | Move the strategy camera |
| Q / E | Rotate camera |
| Mouse wheel | Zoom |
| Middle mouse drag | Pan camera |
| Left click / drag | Select units |
| Right click | Issue contextual command / cancel placement |
| R | Rotate building preview |
| View button / V | Switch to player view |

| Key / Input | Player View |
|---|---|
| W, A, S, D / Arrow keys | Move |
| Page Up / Page Down | Move forward / backward |
| Mouse | Look around |
| Shift | Run |
| Space | Jump |
| V | Return to strategy view |
| Esc | Release cursor / exit mouse-look lock |

## Performance

The project targets a scalable PC experience, including lower-spec integrated graphics during development.

- Low, Medium, High and Ultra graphics preset foundation
- Modular meshes and reusable materials
- Texture mipmaps and procedural asset generation
- Vegetation detail management
- Separate visual and exploration collision meshes for complex monuments

**Development test target:** 1280 × 720 at a playable frame rate on an Intel UHD Graphics laptop with 8 GB RAM. This is a target, not a benchmark or official minimum system requirement. Actual performance must be measured in the Unity Editor and desktop builds.

## Development Status

| Area | Status |
|---|---|
| Unity project foundation | Implemented |
| Main menu and settings foundation | Implemented / evolving |
| Free Kingdom playable prototype | Active development |
| RTS and player exploration views | Implemented prototype |
| World, agriculture and construction systems | Active development |
| Heritage 3D asset library | Active development |
| Dynamic day and night | Implemented prototype |
| Save system and localization foundation | In development; end-to-end coverage not verified |
| Complete historical campaigns | Planned |
| Advanced governance and living society | Planned |
| Release builds and performance certification | Pending |

## Roadmap

### Phase 1 — Stable, Playable Settlement

- [x] Unity core architecture and game-mode foundation
- [x] Free Kingdom gameplay prototype
- [x] Resource gathering and construction systems
- [x] RTS and first-person camera integration
- [x] Day and night environment
- [ ] Full regression testing and stable save/load
- [ ] Refined pathfinding and construction placement

### Phase 2 — Visual Heritage and Living World

- [x] Initial detailed Vatadageya replacement model
- [ ] High-quality royal palace and Thuparamaya monastery complex
- [ ] Historical architecture library with modular building assets
- [ ] More realistic character models, rigs and animations
- [ ] Detailed indigenous vegetation, water and wildlife
- [ ] Level-of-detail, texture and lighting optimization

### Phase 3 — Kingdom Management

- [ ] Family and profession-driven settlement simulation
- [ ] Trade routes, markets, taxation and treasury
- [ ] Agricultural irrigation and reservoir systems
- [ ] Royal council, laws, citizen satisfaction and governance
- [ ] Diplomacy, independent settlements and strategic conflict

### Phase 4 — Historical Campaigns and Release

- [ ] Researched campaign scenarios and historical storytelling
- [ ] Sinhala, Tamil and English localization completion
- [ ] Accessibility, balance and playtesting
- [ ] Desktop builds, optimization and release documentation

Roadmap items are priorities, not promised release dates.

## Contributing and Feedback

This project is currently maintained as an independent development effort.

Authorized collaborators should use focused feature branches, descriptive commits and pull requests. Feedback, historical corrections, performance observations and reproducible bug reports are especially valuable.

Before reporting an issue, include the Unity version, operating system, reproduction steps and relevant Console errors or screenshots.

## Rights, Credits and Third-Party Assets

**Project creator and developer:** [Senith Kuruvitage](https://github.com/senithkuruvitage).

The project uses Unity and associated packages, Blender-based tools and reference-inspired original assets. Third-party packages, fonts, geographical datasets, reference material, artwork and audio may have separate license and attribution requirements.

This README does not grant an open-source license, permission to redistribute the project, or permission to reuse its models, artwork or branding. Consult the actual repository license, if present, and applicable third-party terms before use or redistribution. If an asset's license is uncertain, obtain permission or replace it before public distribution.

## Vision

CEYLON is being developed with one goal: to create an engaging historical strategy experience that celebrates Sri Lanka's cultural heritage while allowing players to build, explore and shape a living kingdom.

---

<div align="center">

**CEYLON: Legacy of Kingdoms**

*An independent game development project from Sri Lanka.*

[Developer Profile](https://github.com/senithkuruvitage)

</div>
