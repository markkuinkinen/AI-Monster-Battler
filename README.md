# AI-Battler

**An AI-driven, procedurally generated turn-based monster battle game built with Unity and C#.**

AI-Battler is a game prototype developed as part of my Bachelor's thesis at Metropolia University of Applied Sciences. It explores how Large Language Models (LLMs) can be used to generate game entities, create unique encounters and influence gameplay.

Instead of choosing from a predefined collection of monsters, players describe a creature in natural language. The game uses AI to turn that description into a playable monster with its own appearance, elemental types, statistics and combat moves. An AI-generated opponent is then created, and the two battle in a turn-based combat system.

## Screenshots

<img width="1113" height="622" alt="Screenshot 2026-05-05 223029" src="https://github.com/user-attachments/assets/db552db8-7066-4a9d-9d72-3fa9c7a779a7" />


<img width="2187" height="1068" alt="image" src="https://github.com/user-attachments/assets/19ade78f-9672-4aa3-9ee7-9575050b80f2" />


## Features

- **Natural language monster creation:** Describe a monster in your own words and have the game turn it into a playable character.
- **AI-generated opponents:** Enemy monsters are created using randomly combined prompt templates and style modifiers.
- **Procedural monster statistics and moves:** Each monster receives elemental types, combat statistics and four generated moves.
- **AI-generated artwork:** Unique monster images are generated based on their descriptions.
- **AI-controlled opponents:** A locally running language model receives the current battle state and selects the enemy's moves.
- **Dynamic environments:** Battle backgrounds are selected based on the generated enemy's characteristics.
- **Turn-based combat:** Includes elemental effectiveness, damage calculations, status effects and temporary stat modifiers.

## How It Works

The game combines a locally running language model with an external image generation service.

### 1. Monster Generation

The player enters a natural language description of the monster they want to create.

The description is sent to a locally running LLM, which generates structured monster data in JSON format. This includes:

- Monster name
- Primary and secondary elemental types
- Health, attack, defence and speed statistics
- Four combat moves, including damage, healing and stat-modifying abilities

The generated JSON is parsed into the game's internal C# data structures and used to create the playable monster.

Enemy monsters follow a similar process, but their prompts are constructed using randomly selected combinations of 12 creative templates and 16 style modifiers, with additional elemental type constraints.

### 2. Image Generation

Monster artwork is generated using the OpenAI Image Generation API.

The player's original description is used to generate their monster's image, while enemy artwork uses the appearance description produced by the language model.

The API returns image data as a Base64-encoded string. This is decoded into a Unity texture and displayed directly in the game without needing to save the generated image to disk.

### 3. Battle Environment Selection

Before combat begins, the local language model selects a suitable environment from a collection of predefined backgrounds.

It considers the enemy monster's name, elemental types and appearance description when choosing the environment.

### 4. Turn-Based Combat

Combat follows a turn-based structure inspired by creature-battling games.

Players select from four generated moves, while the enemy's actions are selected by the language model.

The battle system includes:

- Damage calculations based on attack, defence and move power.
- Ten elemental types with different effectiveness multipliers.
- Status effects such as burning, freezing, paralysis and stun.
- Temporary attack and defence modifiers.
- Dynamic move descriptions and effectiveness indicators.
- Health bars and a real-time battle log.

### 5. AI Enemy Decision-Making

At the beginning of each enemy turn, the game sends the local LLM a text representation of the current battle state.

This includes both monsters' health and elemental types, as well as the enemy's available moves and their properties.

The model is instructed to select a move and return its index. The response is parsed, with a random move used as a fallback if the response cannot be interpreted.

## Technologies

| Technology | Purpose |
|---|---|
| Unity | Game engine and application development |
| C# | Game logic, combat systems and AI integration |
| Qwen 3 1.7B | Locally running language model |
| LLMUnity | Unity integration for local LLM inference |
| OpenAI API | Procedural monster image generation |
| JSON | Structured monster data and LLM responses |
| Unity Coroutines / Async Tasks | Handling asynchronous generation and model responses |

## Results and Findings

The prototype was tested extensively throughout development, with several hundred observed test sessions.

**What worked well:**
- Monster generation consistently produced usable structured JSON without generation failures during testing.
- Generated artwork was visually varied and generally matched the descriptions.
- Background selection reliably chose environments appropriate to the generated enemies.
- Randomised prompt combinations produced a wide variety of opponents.

**Limitations identified:**
- Enemy move selection was the weakest part of the system. The small language model struggled with tactical decisions and sometimes repeatedly selected unsuitable moves.
- Generating monsters and their images took approximately 20–30 seconds.
- External image generation introduced an internet dependency and recurring API costs.
- Generated monster names could become repetitive.

The project demonstrated that smaller locally running language models can be effective at constrained creative generation, but may struggle with tasks requiring more complex strategic reasoning.

## Future Improvements

Potential improvements identified during the project include:

- Replacing LLM-based combat decisions with a dedicated rule-based or heuristic system.
- Introducing additional combat mechanics, such as limited move uses and an item system.
- Improving monster naming and generated content validation.
- Exploring locally hosted image generation to reduce external API dependencies and costs.

## Running the Project

This repository contains the Unity project source code.

To explore the project:

1. Clone the repository.
2. Open Unity Hub and select **Add project from disk**.
3. Select the cloned project folder.
4. Open the project using its configured Unity Editor version.
5. Ensure the local LLM and LLMUnity dependencies are configured.
6. Configure OpenAI API access locally for monster image generation.

**Note:** An internet connection and valid OpenAI API credentials are required for image generation.

## About the Project

**Author:** Markku Inkinen  
**Institution:** Metropolia University of Applied Sciences  
**Degree:** Bachelor of Engineering – Information Technology  
**Professional Major:** Game Development  
**Project Type:** Bachelor's Thesis  
**Date:** April 2026

**Thesis:** *Using Large Language Models to Generate and Control Game Entities in a Turn-Based Battle System.*

This project was developed to explore the possibilities and limitations of integrating generative AI into game development, particularly procedural content generation and AI-driven gameplay.
