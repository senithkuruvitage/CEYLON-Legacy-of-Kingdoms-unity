<div align="center">

# CEYLON: Legacy of Kingdoms

**Build a kingdom. Lead a civilization. Preserve a legacy.**

*A historical real-time strategy and immersive world simulation game inspired by Sri Lanka.*

[![Unity 6](https://img.shields.io/badge/Unity-6-19201D?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/)
[![C%23](https://img.shields.io/badge/C%23-Gameplay-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![URP](https://img.shields.io/badge/Rendering-URP-315A73?style=for-the-badge)](https://unity.com/)
[![Blender](https://img.shields.io/badge/Blender-3D-E87D0D?style=for-the-badge&logo=blender&logoColor=white)](https://www.blender.org/)
[![Development](https://img.shields.io/badge/Status-Early%20Development-B88A3B?style=for-the-badge)](#development-status)

<img src="docs/images/main-menu.webp" width="100%" alt="CEYLON main menu with Sri Lankan historical artwork, gold typography and language selection">

**An independent game by [Senith Kuruvitage](https://github.com/senithkuruvitage) · Sri Lanka 🇱🇰**

[Overview](#overview) · [Game Modes](#game-modes) · [Showcase](#development-showcase) · [Architecture](#system-architecture) · [Status](#development-status) · [Roadmap](#roadmap) · [Getting Started](#getting-started)

</div>

---

## Overview

**CEYLON: Legacy of Kingdoms** brings the landscapes, kingdoms and architectural heritage of Sri Lanka into a 3D strategy experience. Its vision is to let players govern a growing civilization from above, then step into the same world to explore its settlements, people and monuments at human scale.

Rather than treating history as a backdrop, the project aims to connect world-building, resource management, agriculture, governance, military strategy and cultural heritage in one evolving simulation.

> [!IMPORTANT]
> CEYLON is an early-stage solo development project, not a finished commercial game. The Free Kingdom prototype is the main development focus. Historical campaigns, full localization, simulation depth and release readiness remain works in progress.

| Project | Details |
| :--- | :--- |
| Genre | Historical RTS · Civilization Building · Immersive Exploration |
| Setting | Sri Lanka across historical periods |
| Target platform | PC desktop |
| Engine | Unity 6 · Universal Render Pipeline (URP) |
| Language | C# |
| Perspectives | Overhead strategy view and direct player exploration |
| Localization | English · සිංහල · தமிழ் — foundation in development |
| Development model | Independent / solo |
| Creator | Senith Kuruvitage |

## Game Modes

<div align="center">
<img src="docs/images/game-modes.webp" width="100%" alt="Historical Campaign and Free Kingdom mode selection screen">
</div>

| Historical Campaign | Free Kingdom |
| :--- | :--- |
| **Campaign foundation / planned content** | **Active playable prototype** |
| Explore historical scenarios through structured chapters, narrative events and an interactive historical atlas. | Start a settlement, direct villagers, gather resources, construct buildings and shape the kingdom through strategic decisions. |
| Research-led stories, educational context and period-specific objectives are planned. | The current gameplay loop is being expanded toward richer economy, governance and society simulation. |

### Historical campaign vision

<div align="center">
<img src="docs/images/historical-campaigns.webp" width="100%" alt="Historical campaign selection with Sri Lanka atlas, chapter list and locked Anuradhapura preview">
<sub>Historical atlas and chapter selection preview — locked chapters are not playable campaigns.</sub>
</div>

The planned journey spans early settlements and kingdoms, ancient and medieval capitals, colonial periods and modern milestones. Proposed chapters include Tambapanni, Upatissagama, Anuradhapura, Polonnaruwa, Dambadeniya, Yapahuwa, Kurunegala, Gampola, Kotte, Sitawaka and Kandy, followed by later periods.

Dates, narratives and portrayals will be reviewed against historical research; the atlas currently presents a development interpretation rather than a definitive historical reference.

## Gameplay & World

### Command from above. Explore from within.

| Strategy view | Player view |
| :--- | :--- |
| Manage resources, select villagers, issue orders, plan layouts and oversee construction. | Walk at ground level, explore accessible buildings, approach monuments and experience the environment directly. |

The two perspectives are designed to share a single kingdom and world state.

| System | Current scope |
| :--- | :--- |
| **Settlement & economy** | Wood, food, gold and stone gathering; inventory and resource delivery |
| **Villagers** | Selection, movement, professions, gathering and construction assignments |
| **Construction** | Categorized build menu, placement checks, rotation and builder-driven progress |
| **Agriculture** | Rice paddy preparation, growth and harvesting prototype |
| **Military & progression** | Foundational troop, defensive structure, raid and age-progression work |
| **Exploration** | Player movement, running, jumping, mouse look and camera switching prototype |
| **Environment** | Terrain, vegetation, water, weather, day/night lighting and night torches |
| **Wildlife** | Initial 3D animal asset development; behavior and ecosystem integration still evolving |

### Cultural identity & heritage

The architecture is shaped by Sri Lankan visual identity: traditional dwellings, agricultural structures, walls and gates, Buddhist temple and stupa models, and the Polonnaruwa Vatadageya interpretation.

Heritage models are reference-inspired original development assets, not archaeological surveys or photogrammetric replicas. Respectful representation and historical review remain priorities throughout production.

## Development Showcase

<table>
  <tr>
    <td width="50%" align="center">
      <img src="docs/images/settings.webp" width="100%" alt="Ornate settings menu showing display, graphics and audio options"><br>
      <strong>Settings &amp; presentation</strong><br>
      <sub>Display, graphics quality, frame-rate and audio controls.</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/images/vatadageya-blender.webp" width="100%" alt="Polonnaruwa Vatadageya model in Blender with circular platform, central stupa and Buddha statues"><br>
      <strong>Heritage in 3D</strong><br>
      <sub>Editable Vatadageya architecture developed in Blender.</sub>
    </td>
  </tr>
  <tr>
    <td colspan="2" align="center">
      <img src="docs/images/unity-csharp-development.webp" width="100%" alt="C sharp MainMenuController source code and Unity project folders"><br>
      <strong>Behind the game: Unity &amp; C#</strong><br>
      <sub>Interface controllers, modular game systems and project structure.</sub>
    </td>
  </tr>
</table>

*All six visuals in this README are supplied project previews from development; they illustrate the interface and production workflow, not final-release gameplay footage.*

## System Architecture

CEYLON is organized around a modular Unity runtime, separating interface presentation, session initialization, gameplay rules, world systems and shared services. This is a **logical architecture overview** of the current project direction, not a literal class dependency graph.

```mermaid
flowchart TD
    P["Player"] --> UI["Presentation layer<br/>Main menu · Mode selection · HUD"]
    UI --> MODE["Core / session bootstrap"]
    MODE --> FK["Free Kingdom<br/>Active prototype"]
    MODE -.-> HC["Historical campaign<br/>Atlas & chapter foundation"]
    FK --> SIM["Gameplay simulation"]
    FK --> WORLD["World simulation"]
    FK --> VIEW["RTS camera / Player controller"]
    SIM --> RES["Resources · Economy"]
    SIM --> UNITS["Villagers · Construction<br/>Agriculture · Military · Progression"]
    WORLD --> ENV["Terrain · Water · Vegetation<br/>Weather · Day/night · Wildlife"]
    WORLD --> HER["Heritage assets<br/>Meshes · Materials · Colliders"]
    SIM --> HUD["Gameplay HUD / feedback"]
    WORLD --> HUD
    VIEW --> HUD
    MODE --> SH["Shared services<br/>Settings · Localization · Save foundation"]
    SIM -.-> SH
    ENV --> URP["Unity 6 / URP<br/>Rendering · Physics · Input"]
    HER --> URP
    VIEW --> URP
    classDef core fill:#594321,stroke:#c49a53,color:#fff8e7;
    classDef runtime fill:#24463c,stroke:#6d9a85,color:#fff;
    classDef future fill:#574737,stroke:#d0ab71,color:#fff,stroke-dasharray:5 5;
    class UI,MODE,FK core;
    class SIM,WORLD,VIEW,URP runtime;
    class HC future;
```

Solid arrows show conceptual runtime flow; dashed arrows highlight foundations or integration still being developed.

### Architecture responsibilities

| Layer | Responsibility |
| :--- | :--- |
| Presentation | Menu navigation, game-mode configuration, historical atlas, settings and in-game HUD |
| Session / Core | Bootstrapping, game mode and world session initialization |
| Gameplay | Unit commands, economy, gathering, construction and progression |
| World | Terrain, vegetation, water, environmental simulation and heritage geometry |
| Shared services | Settings, performance configuration, localization and persistence foundations |
| Engine & tools | Unity rendering, input, physics and asset pipeline; Blender for editable 3D content |

<details>
<summary><strong>Representative source structure</strong></summary>

```text
CEYLON-Legacy-of-Kingdoms-unity/
├── Assets/
│   └── _CEYLON/
│       ├── Campaigns/
│       ├── Core/
│       ├── Editor/
│       ├── Gameplay/
│       │   └── FreeKingdom/
│       │       ├── Bootstrap/
│       │       ├── Camera/
│       │       ├── Configuration/
│       │       ├── Settlement/
│       │       └── World/
│       ├── Localization/
│       ├── Resources/
│       ├── SaveSystem/
│       ├── Settings/
│       ├── Tests/
│       ├── UI/
│       │   ├── MainMenu/
│       │   ├── GameModes/
│       │   ├── Gameplay/
│       │   ├── HistoricalAtlas/
│       │   └── Settings/
│       └── World/
├── Packages/
├── ProjectSettings/
├── docs/
│   └── images/
└── README.md
```

*Representative structure based on the existing project documentation; individual folders may evolve.*

</details>

## Technology Stack

| Technology | Role |
| :--- | :--- |
| Unity 6 | Game engine, runtime and editor |
| C# | Gameplay logic, system managers, UI controllers and procedural geometry |
| Universal Render Pipeline | Real-time lighting, materials and rendering |
| Unity UI Toolkit | Interface screens and controllers |
| Unity Input System | Player and strategy input |
| Unity Terrain / Terrain Tools | Environment and terrain development |
| Unity AI Navigation | Navigation package and pathfinding foundation |
| Unity Localization | Multilingual architecture |
| Blender | 3D modeling and heritage asset production |
| Python | Asset-generation and development utilities |
| Git / GitHub | Version control and project development |

## Development Status

**Snapshot: 28 December 2026 · Early development / pre-alpha**

| Area | Status | Scope |
| :--- | :--- | :--- |
| Unity foundation | Established | Core project, menu and settings foundation |
| Game-mode selection | Established | Free Kingdom setup and historical campaign preview |
| Free Kingdom | Prototype | Core settlement and strategy gameplay |
| RTS / player exploration | Prototype | Two perspectives and direct exploration |
| Economy & agriculture | In progress | Resource delivery, gathering, farming and construction |
| Living environment | In progress | Landscape, vegetation, water, weather and day/night systems |
| Wildlife & characters | In progress | 3D animals and character animation work |
| Heritage asset library | In progress | Architectural models and exploration geometry |
| Save & localization | Foundation | End-to-end coverage and translations require validation |
| Historical campaigns | Planned / foundation | Atlas and chapter previews; full scenarios pending |
| Advanced society & governance | Planned | Deeper simulation, kingdom decisions and progression |
| Desktop release | Pending | Packaging, stability and performance validation |

Recent repository milestones: landscape and character animation expansion ([PR #9](https://github.com/senithkuruvitage/CEYLON-Legacy-of-Kingdoms-unity/pull/9)), environment and 3D animal development ([PR #10](https://github.com/senithkuruvitage/CEYLON-Legacy-of-Kingdoms-unity/pull/10)).

The status reflects project documentation and recent repository history, not a full test of a current Unity build.

## Roadmap

A proposed milestone-based plan for solo development. Scope and order may change; no release dates are promised.

| Milestone | Key deliverables |
| :--- | :--- |
| **01 · Core prototype stabilization** | Refine camera, input, minimap and fast travel; fix regressions; validate save/load and core settlement loop. |
| **02 · Living Sri Lankan world** | Improve rivers, lakes, waterfalls, caves, mountains and weather; refine wildlife, character animations and environmental interactions. |
| **03 · Kingdom simulation** | Deepen gathering, agriculture, trade, professions, governance, AI and age progression. |
| **04 · Heritage & historical vertical slice** | Expand monuments and interiors; produce a researched, playable first historical chapter with narrative and encyclopedia content. |
| **05 · Campaign expansion & polish** | Add further historical chapters and objectives; improve trilingual coverage, accessibility, audio and interface consistency. |
| **06 · Desktop preview release** | Profile and optimize performance, run regression tests, validate Windows/Linux builds and prepare a documented public preview when ready. |

The near-term priority is a polished, playable vertical slice before expanding the full historical scope.

## Getting Started

### Requirements

- Unity Hub and the editor version listed in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) (repository snapshot: `6000.7.0f1`).
- Git; Git LFS if the checked-out repository uses LFS-managed files.
- Blender is optional for editing source models.

### Open the project

For users authorized to access the repository:

```bash
git clone https://github.com/senithkuruvitage/CEYLON-Legacy-of-Kingdoms-unity.git
cd CEYLON-Legacy-of-Kingdoms-unity
```

If Git LFS is configured, also run `git lfs install` and `git lfs pull`.

1. Add the cloned project folder in Unity Hub.
2. Open it with the version specified in `ProjectSettings/ProjectVersion.txt`.
3. Wait for package resolution, shader compilation and asset import.
4. Open the existing main menu scene. If it must be generated, use **CEYLON → UI → Generate Main Menu Scene** after backing up customized scenes.
5. Ensure the Free Kingdom world scene is in the build scene list.
6. Enter Play Mode and configure a Free Kingdom session.

<details>
<summary><strong>Prototype controls</strong></summary>

| Input | Strategy view |
| :--- | :--- |
| W / A / S / D or arrows | Move strategy camera |
| Q / E | Rotate camera |
| Mouse wheel | Zoom |
| Middle mouse drag | Pan camera |
| Left click / drag | Select units |
| Right click | Contextual order / cancel placement |
| R | Rotate building preview |
| View button / V | Switch to player view |

| Input | Player view |
| :--- | :--- |
| W / A / S / D or arrows | Move |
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

## Rights, Credits and Third-Party Assets

**Development target:** 1280 × 720 on an Intel UHD Graphics laptop with 8 GB RAM at a playable frame rate. This is a development goal, not a verified benchmark or published minimum specification.

## Creator & Credits

<table>
  <tr>
    <td>
      <strong>Senith Kuruvitage</strong><br>
      Project creator · Solo game developer<br>
      Game design, UI/UX, C# development, world-building and 3D asset workflow.
      <br><br>
      <a href="https://github.com/senithkuruvitage">GitHub profile</a>
    </td>
  </tr>
</table>

Unity, Blender, third-party packages, fonts, geographical datasets, reference material and other external assets may be subject to their own terms and attribution requirements.

This README does not grant an open-source license or permission to redistribute or reuse project code, models, artwork or branding. Refer to the repository's actual license, if present, and applicable third-party terms. Resolve unclear asset permissions before distribution.

---

<div align="center">

**CEYLON: Legacy of Kingdoms**

*An independent game development project from Sri Lanka.*

[Developer Profile](https://github.com/senithkuruvitage) · [Project Repository](https://github.com/senithkuruvitage/CEYLON-Legacy-of-Kingdoms-unity)

</div>
