using UnityEngine;
using System;
using System.Text.RegularExpressions;

public class MonsterGenerator : MonoBehaviour
{
    public enum MoveCategory
    {
        Damage,
        Heal,
        Buff,
        Debuff
    }

    public enum StatusEffect
    {
        None,
        Burnt,
        Frozen,
        Paralyzed,
        Asleep,
        Stunned,
        Protected
    }

    [System.Serializable]
    public class MoveData
    {
        public string moveName;
        public string moveType;
        public string moveCategory; // "Damage", "Heal", "Buff", "Debuff"
        public int power;
        public int accuracy;
        public string effect;
        public string description;
    }

    [System.Serializable]
    public class MonsterData
    {
        public string monsterName;
        public string primaryType;
        public string secondaryType;
        public int hp;
        public int maxHp;
        public int attack;
        public int defense;
        public int speed;
        public string imagePrompt;
        public MoveData[] moves;
        
        // Battle state (not part of JSON generation)
        [System.NonSerialized] public int currentHp;
        [System.NonSerialized] public StatusEffect currentStatus;
        [System.NonSerialized] public int attackModifier; // For buffs/debuffs
        [System.NonSerialized] public int defenseModifier; // For buffs/debuffs

        public void InitializeBattleState()
        {
            maxHp = hp;
            currentHp = hp;
            currentStatus = StatusEffect.None;
            attackModifier = 0;
            defenseModifier = 0;
        }
    }
    
    private string[] types = { "Fire", "Water", "Nature", "Electric", "Ice", "Rock", "Air", "Poison", "Shadow", "Light" };
    
    // Varied prompt templates for more diversity
    private string[] promptTemplates = {
        "Generate a completely random and unique battle monster. Be creative and unexpected.",
        "Create a bizarre and original monster that combines unusual elements. Think outside the box.",
        "Design a monster inspired by mythology, folklore, or urban legends. Make it distinctive.",
        "Invent a monster based on natural phenomena, celestial objects, or abstract concepts.",
        "Create a monster that blends multiple unexpected themes or aesthetics together.",
        "Generate a monster with a unique gimmick or unusual characteristic that makes it memorable.",
        "Design a monster inspired by an emotion, season, or time of day.",
        "Create a monster that would fit in an extreme environment (deep ocean, volcano, arctic, space, etc).",
        "Invent a monster with an unusual evolutionary trait or adaptation.",
        "Generate a monster that represents a fusion of technology and nature."
    };

    private string[] styleModifiers = {
        "ancient", "futuristic", "ethereal", "mechanical", "organic", "crystalline", 
        "spectral", "armored", "elegant", "savage", "mystical", "corrupted",
        "radiant", "eldritch", "clockwork", "primal", "cosmic", "volcanic"
    };

    public string MONSTER_GENERATION_PROMPT
    {
        get
        {
            string typesList = string.Join(", ", types);
            return $@"Generate a battle monster from the user's description.

Return ONLY valid JSON in this exact structure:
{{
    ""monsterName"": """",
    ""primaryType"": """",
    ""secondaryType"": """",
    ""hp"": 0,
    ""attack"": 0,
    ""defense"": 0,
    ""speed"": 0,
    ""imagePrompt"": """",
    ""moves"": [
    {{
        ""moveName"": """",
        ""moveType"": """",
        ""moveCategory"": """",
        ""power"": 0,
        ""accuracy"": 0,
        ""effect"": """",
        ""description"": """" // A flavorful description of the move that can be used in the UI
    }}
    ]
}}

Rules:
- exactly 4 moves with the following distribution:
  * 2 moves must be ""Damage"" category (offensive attacks)
  * 1 move must be ""Heal"" category (restores HP)
  * 1 move must be either ""Buff"" (strengthens user) or ""Debuff"" (weakens opponent)
- moveCategory must be EXACTLY one of: ""Damage"", ""Heal"", ""Buff"", ""Debuff""
- hp, attack, defense, speed between 20 and 100
- For Damage moves: power between 20 and 60
- For Heal moves: power between 15 and 40 (amount healed)
- For Buff/Debuff moves: power should between 10 and 20
- accuracy between 70 and 100
- primaryType and secondaryType must ONLY be one of: {typesList}
- moveType must ONLY be one of: {typesList}
- secondaryType can be ""None""
- effect should describe:
  * For Damage: any status effect it might inflict (Burnt, Frozen, Paralyzed, Asleep, Stunned) or ""None""
  * For Heal: describe the healing (e.g., ""Restores HP"")
  * For Buff: what stat it boosts (e.g., ""Increases Attack"", ""Increases Defense"", ""Protected status"")
  * For Debuff: what it does to opponent (e.g., ""Lowers Attack"", ""Lowers Defense"", ""Inflicts Paralyzed"")
- Create unique, creative move names that fit the monster's theme
- monsterName should be original and memorable
- imagePrompt should be a detailed description for generating an image of the monster
- output only JSON, no explanation";
        }
    }

    public string GenerateRandomEnemyPrompt()
    {
        // Pick a random prompt template
        string template = promptTemplates[UnityEngine.Random.Range(0, promptTemplates.Length)];
        
        // Add a random style modifier about 60% of the time
        if (UnityEngine.Random.value > 0.4f)
        {
            string style = styleModifiers[UnityEngine.Random.Range(0, styleModifiers.Length)];
            template += $" Give it a {style} aesthetic.";
        }
        
        // Add random type constraints about 70% of the time
        if (UnityEngine.Random.value > 0.3f)
        {
            int numTypes = UnityEngine.Random.Range(1, 3); // 1 or 2 types
            string primaryType = types[UnityEngine.Random.Range(0, types.Length)];
            
            if (numTypes == 1)
            {
                template += $" It should be a {primaryType} type.";
            }
            else
            {
                string secondaryType = types[UnityEngine.Random.Range(0, types.Length)];
                // Ensure secondary is different from primary
                while (secondaryType == primaryType)
                {
                    secondaryType = types[UnityEngine.Random.Range(0, types.Length)];
                }
                template += $" It should be a {primaryType}/{secondaryType} type.";
            }
        }
        
        // Add emphasis on uniqueness
        template += " Make it completely original - avoid common or predictable designs.";
        
        Debug.Log($"Generated enemy prompt: {template}");
        return template;
    }

    public MonsterData ParseMonsterFromJSON(string jsonResponse)
    {
        try
        {
            Debug.Log($"Raw LLM Response:\n{jsonResponse}");
            
            // Remove any markdown formatting if present
            jsonResponse = jsonResponse.Trim();
            
            // Remove markdown code blocks
            if (jsonResponse.Contains("```json"))
            {
                jsonResponse = Regex.Replace(jsonResponse, @"```json\s*", "");
            }
            if (jsonResponse.Contains("```"))
            {
                jsonResponse = Regex.Replace(jsonResponse, @"```", "");
            }
            
            // Extract JSON object using regex (find content between first { and last })
            Match match = Regex.Match(jsonResponse, @"\{.*\}", RegexOptions.Singleline);
            if (match.Success)
            {
                jsonResponse = match.Value;
            }
            
            jsonResponse = jsonResponse.Trim();
            
            Debug.Log($"Cleaned JSON:\n{jsonResponse}");
            
            MonsterData monster = JsonUtility.FromJson<MonsterData>(jsonResponse);
            
            // Validate the parsed data
            if (monster == null)
            {
                Debug.LogError("JsonUtility returned null");
                return null;
            }
            
            if (string.IsNullOrEmpty(monster.monsterName))
            {
                Debug.LogWarning("Monster name is empty - possible parsing issue");
            }
            
            if (monster.moves == null || monster.moves.Length != 4)
            {
                Debug.LogWarning($"Expected 4 moves, got {monster.moves?.Length ?? 0}");
            }

            // Validate move categories
            ValidateMoveCategories(monster);
            
            // Initialize battle state
            monster.InitializeBattleState();
            
            Debug.Log($"Successfully parsed monster: {monster.monsterName}");
            return monster;
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to parse monster JSON: {e.Message}\n\nRaw Response:\n{jsonResponse}\n\nStack Trace:\n{e.StackTrace}");
            return null;
        }
    }

    private void ValidateMoveCategories(MonsterData monster)
    {
        if (monster.moves == null) return;

        int damageCount = 0;
        int healCount = 0;
        int buffDebuffCount = 0;

        foreach (var move in monster.moves)
        {
            if (move == null) continue;

            switch (move.moveCategory)
            {
                case "Damage":
                    damageCount++;
                    break;
                case "Heal":
                    healCount++;
                    break;
                case "Buff":
                case "Debuff":
                    buffDebuffCount++;
                    break;
                default:
                    Debug.LogWarning($"Unknown move category: {move.moveCategory} for move {move.moveName}");
                    break;
            }
        }

        Debug.Log($"Move distribution - Damage: {damageCount}, Heal: {healCount}, Buff/Debuff: {buffDebuffCount}");

        if (damageCount < 2)
        {
            Debug.LogWarning($"Monster should have 2 Damage moves, but has {damageCount}");
        }
        if (healCount < 1)
        {
            Debug.LogWarning($"Monster should have 1 Heal move, but has {healCount}");
        }
        if (buffDebuffCount < 1)
        {
            Debug.LogWarning($"Monster should have 1 Buff/Debuff move, but has {buffDebuffCount}");
        }
    }

    // Type effectiveness chart
    public static float GetTypeEffectiveness(string attackType, string defenseType)
    {
        // Return 1.0 for normal effectiveness by default
        if (string.IsNullOrEmpty(attackType) || string.IsNullOrEmpty(defenseType) || defenseType == "None")
            return 1.0f;

        // Convert to lowercase for comparison
        string atk = attackType.ToLower();
        string def = defenseType.ToLower();

        // Fire effectiveness
        if (atk == "fire")
        {
            if (def == "water" || def == "rock") return 0.5f;
            if (def == "nature" || def == "ice") return 2.0f;
        }
        // Water effectiveness
        else if (atk == "water")
        {
            if (def == "fire" || def == "rock") return 2.0f;
            if (def == "nature" || def == "electric") return 0.5f;
        }
        // Nature effectiveness
        else if (atk == "nature")
        {
            if (def == "water" || def == "rock") return 2.0f;
            if (def == "fire" || def == "ice") return 0.5f;
        }
        // Electric effectiveness
        else if (atk == "electric")
        {
            if (def == "water" || def == "air") return 2.0f;
            if (def == "nature" || def == "rock") return 0.5f;
        }
        // Ice effectiveness
        else if (atk == "ice")
        {
            if (def == "nature" || def == "rock" || def == "air") return 2.0f;
            if (def == "fire") return 0.5f;
        }
        // Rock effectiveness
        else if (atk == "rock")
        {
            if (def == "fire" || def == "electric") return 2.0f;
            if (def == "water" || def == "nature" || def == "ice") return 0.5f;
        }
        // Air effectiveness
        else if (atk == "air")
        {
            if (def == "nature" || def == "poison") return 2.0f;
            if (def == "electric" || def == "ice") return 0.5f;
        }
        // Poison effectiveness
        else if (atk == "poison")
        {
            if (def == "water" || def == "nature") return 2.0f;
            if (def == "rock" || def == "air") return 0.5f;
        }
        // Shadow effectiveness
        else if (atk == "shadow")
        {
            if (def == "light") return 2.0f;
        }
        // Light effectiveness
        else if (atk == "light")
        {
            if (def == "poison" || def == "shadow") return 2.0f;
        }

        return 1.0f; // Normal effectiveness
    }
}
