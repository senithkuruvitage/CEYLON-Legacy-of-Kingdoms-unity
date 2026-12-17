# CEYLON: Legacy of Kingdoms

## Game Design Document

- Status: Living Design Document
- Developer: Senith Kuruvitage
- Engine: Unity 6 URP
- Platform: PC
- Genre: Historical RTS and Civilization Simulation
- Languages: English, Sinhala, Tamil

## 1. Game Vision

CEYLON: Legacy of Kingdoms is a historically inspired
strategy and civilization simulation game focused on
Sri Lanka.

Players experience history, establish settlements,
develop civilizations, govern kingdoms, manage resources,
command armies, and shape the development of society.

The game combines historical education with engaging
strategy gameplay.

## 2. Game Modes

### 2.1 Historical Campaign Mode

- Follow Sri Lanka's documented historical timeline.
- Experience historical kingdoms and major events.
- Preserve established historical outcomes.
- Allow player freedom within historical constraints.
- Maintain settlements and civilization development
  across historical chapters.
- Clearly distinguish historical evidence, chronicle
  accounts, reconstructions, and gameplay fiction.

### 2.2 Free Kingdom Mode

- Begin with a small settlement and limited resources.
- Develop villages, towns, cities, and kingdoms.
- Expand territorial control across Sri Lanka.
- Unite the island through diplomacy or warfare.
- Establish international trade and diplomatic relations.
- Develop naval technology and explore overseas regions.
- Create an alternative history through player decisions.
- Support multiple victory conditions and continued play.

## 3. Historical Campaign Chapters

The following chapter list is provisional and requires
historical research, including overlapping kingdoms
and the Portuguese colonial period.

01. Tambapanni
02. Upatissagama
03. Anuradhapura
04. Polonnaruwa
05. Dambadeniya
06. Yapahuwa
07. Kurunegala
08. Gampola
09. Kotte
10. Sitawaka
11. Kandy
12. Dutch Ceylon
13. British Ceylon
14. Independence
15. Republic of Sri Lanka
16. Modern Sri Lanka

## 4. Campaign Structure

Era
  -> Chapter
      -> Mission
          -> Cinematic or Gameplay

Mission Briefing
  -> Mission Objectives
  -> Difficulty
  -> Loading Screen
  -> Gameplay
  -> Mission Completion
  -> Progression

## 5. Historical Interactive Atlas

- Era-specific territorial boundaries.
- Historical capital locations.
- Cities and settlements.
- Rivers, reservoirs, and irrigation networks.
- Ports and trade routes.
- Fortifications and archaeological locations.
- Historical timeline navigation.
- Estimated or disputed boundaries must be identified.
- Historical information must include reliable sources.

## 6. Persistent Civilization System

Preserve world data across missions and chapters.

- Buildings and settlements.
- Roads, bridges, and infrastructure.
- Agricultural lands and reservoirs.
- Population and family generations.
- Economic development.
- Cultural and religious heritage.
- Territorial ownership.
- Building maintenance, deterioration, and ruins.

Historical Campaign transitions must respect established
historical events.

Free Kingdom transitions depend on player decisions.

## 7. Living Population System

- Aging and natural death.
- Marriage and family generations.
- Birth and population growth.
- Employment and individual occupations.
- Household income and expenses.
- Migration and inheritance.
- Citizen happiness and social stability.
- Autonomous civilian activities.

## 8. Kingdom Development

- Resource gathering and storage.
- Construction and infrastructure.
- Agriculture and irrigation.
- Markets and trade.
- Education and technology.
- Housing and settlement expansion.
- Fortifications and military development.
- Royal governance and taxation.
- Laws, public complaints, and royal decisions.

## 9. Free Kingdom Progression

Settlement
  -> Village
  -> Town
  -> City
  -> Regional Kingdom
  -> Great Kingdom
  -> Unified Ceylon
  -> Maritime Kingdom
  -> International Power

These are gameplay progression levels rather than
historical eras.

## 10. Naval and International Systems

- Fishing and merchant ships.
- Transport and exploration ships.
- Diplomatic ships and warships.
- Ports and shipbuilding facilities.
- Overseas exploration.
- International trade.
- Foreign kingdoms and diplomacy.
- Naval conflicts and coastal defense.
- Exploration of Indian Ocean regions.

## 11. Technology System

- Agriculture and irrigation.
- Construction and engineering.
- Metallurgy.
- Education and medicine.
- Military technology.
- Naval technology.
- Industry, transport, and communication.

## 12. Victory Conditions

- Unification Victory.
- Economic Victory.
- Military Victory.
- Maritime Victory.
- Cultural Victory.
- Diplomatic Victory.
- Prosperity Victory.

## 13. World Architecture

World Map:
International exploration, trade, and diplomacy.

Sri Lanka Strategic Map:
Kingdoms, territories, capitals, and regional development.

Local 3D Gameplay Map:
Construction, units, resources, population, and combat.

## 14. Visual Identity

- Authentic Sri Lankan historical inspiration.
- Carved stone and royal bronze-gold interfaces.
- Lotus and traditional ornamental designs.
- Cinzel and Noto Sans typography.
- Realistic historical environments.
- Cinematic storytelling.
- Trilingual UI and subtitles.
- Original assets and interface designs.
- No fantasy elements.

## 15. Performance Architecture

- Modular shared game systems.
- Data-driven simulation.
- Region and chunk loading.
- Object pooling.
- Level of Detail.
- Persistent save data.
- Background simulation for unloaded regions.
- Scalable graphics settings.

Initial development environment:
Intel UHD Graphics, 8 GB RAM laptop.

Initial performance target:
1280x720 at 30 FPS on low settings.

## 16. Gameplay Engagement

- Dynamic events and meaningful decisions.
- Diverse mission objectives.
- Autonomous civilian activities.
- Balanced resource management.
- Adjustable game speed.
- Skippable cinematics.
- Avoid repetitive missions and unnecessary waiting.
- Test gameplay with real players.

## 17. Development Strategy

Build shared gameplay systems before expanding both modes.

First complete a playable Tambapanni vertical slice,
validate performance and gameplay quality, and then
expand to additional chapters and Free Kingdom systems.

Historical accuracy, player enjoyment, and technical
performance must remain central development priorities.
