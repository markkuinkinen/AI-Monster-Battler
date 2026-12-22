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
        "Generate a battle monster based on a real animal, but wildly exaggerated and ridiculous. The animal should be the clear inspiration but cranked up to an absurd degree.",
        "Create a monster based on a common household pet or farm animal that has somehow gained enormous power and takes itself very seriously.",
        "Design a monster that looks completely harmless or goofy at first glance but is secretly terrifying. Lean into the contrast.",
        "Create a monster inspired by internet meme culture. It should feel like something that would go viral.",
        "Generate a monster based on an animal famous for being lazy, derpy, or weird (e.g. a capybara, an axolotl, a manatee, a sloth) that somehow became a legendary creature.",
        "Design a monster that is clearly overcompensating. It's small or unassuming but has the most dramatic moves and name imaginable.",
        "Create a monster that is an ordinary animal having an existential crisis and channeling it into combat. Give it a theatrical, overdramatic personality.",
        "Generate a monster based on a bird. Make it unhinged. Birds are unhinged.",
        "Design a monster that is essentially just a very angry small animal that has refused to accept its place in the food chain.",
        "Create a monster based on a deep-sea creature. Make it deeply unsettling but also a little funny-looking.",
        "Generate a monster that is an apex predator but also clearly a bit of a goofball. It knows it's powerful and it's smug about it.",
        "Design a monster inspired by an animal that should not be scary at all but somehow is (e.g. a goose, a swan, a cassowary, a mantis shrimp)."
    };

    private string[] styleModifiers = {
        "derpy but dangerous", "suspiciously smug", "chronically unhinged", "deceptively fluffy",
        "overdramatic", "surprisingly jacked", "deeply chaotic", "sleepy but lethal",
        "ancient and confused", "cosmic and goofy", "aggressively mediocre", "unironically terrifying",
        "extremely done with everything", "feral", "disturbingly cheerful", "built different"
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
- The 2 ""Damage"" moves MUST have DIFFERENT moveTypes from each other:
  * One Damage move MUST match the monster's primaryType.
  * The other Damage move MUST match the secondaryType. If the monster only has one type (secondaryType is ""None""), this second Damage move MUST STILL be a DIFFERENT type from the primaryType, chosen to somewhat fit the monster's description.
- moveCategory must be EXACTLY one of: ""Damage"", ""Heal"", ""Buff"", ""Debuff""
- hp, attack, defense, speed between 20 and 100
- For Damage moves: power between 20 and 60
- For Heal moves: power between 15 and 40 (amount healed)
- For Buff/Debuff moves: power should between 10 and 20
- accuracy between 70 and 100, the higher the power, the lower the accuracy (e.g., a 60 power move might have 75 accuracy, while a 20 power move might have 95 accuracy)
- primaryType and secondaryType must ONLY be one of: {typesList}
- moveType must ONLY be one of: {typesList}
- secondaryType can be ""None""
- effect should describe:
  * For Damage: any status effect it might inflict (Burnt, Frozen, Paralyzed, Asleep, Stunned) or ""None""
  * For Heal: describe the healing (e.g., ""Restores HP"")
  * For Buff: what stat it boosts (e.g., ""Increases Attack"", ""Increases Defense"")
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
        
        // Add a random style modifier about 80% of the time
        if (UnityEngine.Random.value > 0.2f)
        {
            string style = styleModifiers[UnityEngine.Random.Range(0, styleModifiers.Length)];
            template += $" Give it a {style} aesthetic.";
        }
        
        // Always assign types to accurately guide the monster's color scheme
        int numTypes = UnityEngine.Random.Range(1, 3); // 1 or 2 types
        string primaryType = types[UnityEngine.Random.Range(0, types.Length)];
        
        if (numTypes == 1)
        {
            template += $" It must be a {primaryType} type.";
        }
        else
        {
            string secondaryType = types[UnityEngine.Random.Range(0, types.Length)];
            // Ensure secondary is different from primary
            while (secondaryType == primaryType)
            {
                secondaryType = types[UnityEngine.Random.Range(0, types.Length)];
            }
            template += $" It must be a {primaryType}/{secondaryType} type.";
        }

        // Map the generated primary type to an explicitly dictated color
        string colorDesign = primaryType switch
        {
            "Fire" => "red or bright orange",
            "Water" => "blue or cyan",
            "Nature" => "green or earthy brown",
            "Electric" => "yellow or gold",
            "Ice" => "pale blue, white, or crystalline",
            "Rock" => "gray or rugged brown",
            "Air" => "white, sky blue, or light grey",
            "Poison" => "dark purple or toxic green",
            "Shadow" => "black, charcoal, or dark purple",
            "Light" => "bright white, glowing gold, or pale yellow",
            _ => "vibrant"
        };
        
        template += $" Make sure its primary color scheme explicitly uses {colorDesign} prominently to match its {primaryType} typing.";
        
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
