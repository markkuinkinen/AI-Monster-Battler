using LLMUnitySamples;
using UnityEngine;
using LLMUnity;
using System.Threading.Tasks;
using System.Collections;

public class BattleManager : MonoBehaviour
{
    public ChatBot chatBot;
    public MonsterGenerator monsterGenerator;
    public BattleUIManager battleUIManager;
    public BackgroundController backgroundController;
    public ImageGenerator playerImageGenerator;
    public ImageGenerator enemyImageGenerator;

    private MonsterGenerator.MonsterData playerMonster;
    private MonsterGenerator.MonsterData enemyMonster;

    public GameObject chatPanel;
    public GameObject battlePanel;
    public GameObject newBattleButton;
    public GameObject battleLoadingPanel;
    public TMPro.TextMeshProUGUI winCounterText;

    private int winCount = 0;
    private bool lastBattleWon = false;

    private bool playerReady = false;
    private bool enemyReady = false;
    private bool playerImageReady = false;
    private bool enemyImageReady = false;
    private bool isPlayerTurn = true;
    private bool isBattleActive = false;

    // 1: Add a field to loosely store the user's prompt string:
    private string lastUserDescription = "";

    void Start()
    {
        SetMonsterGenerationPrompt();
        battlePanel.SetActive(false);
        newBattleButton?.SetActive(false);
        battleLoadingPanel?.SetActive(false);
    }

    void Update()
    {

    }

    public void SetMonsterGenerationPrompt()
    {
        if (chatBot != null && chatBot.llmAgent != null)
        {
            chatBot.llmAgent.systemPrompt = monsterGenerator.MONSTER_GENERATION_PROMPT;
        }
    }

    public void OnLLMReady()
    {
        GenerateRandomEnemyMonster();
    }

    // 2: Modify OnDescriptionEntered to just save the string, not trigger generation:
    public void OnDescriptionEntered(string description)
    {
        Debug.Log($"User description: {description}");
        lastUserDescription = description;
    }

    public void OnMonsterGenerated(string llmResponse)
    {
        MonsterGenerator.MonsterData monster = monsterGenerator.ParseMonsterFromJSON(llmResponse);
        if (monster != null)
            OnPlayerMonsterGenerated(monster);
    }

    private void OnPlayerMonsterGenerated(MonsterGenerator.MonsterData monster)
    {
        Debug.Log($"Generated Player Monster: {monster.monsterName}");
        Debug.Log($"Type: {monster.primaryType}/{monster.secondaryType}");
        Debug.Log($"Stats - HP: {monster.hp}, ATK: {monster.attack}, DEF: {monster.defense}, SPD: {monster.speed}");
        Debug.Log($"Moves: {monster.moves.Length}");

        playerMonster = monster;

        if (battleUIManager != null)
        {
            battleUIManager.UpdatePlayerMonsterInfo(playerMonster);
            battleUIManager.SetupMoveButtons(playerMonster, this);
        }
        else
        {
            Debug.LogWarning("BattleUIManager reference is missing!");
        }

        // GENERATE IMAGE USING THE PLAYER'S DESCRIPTION, NOT THE LLM PROMPT
        if (playerImageGenerator != null)
        {
            // Use generating from string directly using the stored user text
            playerImageGenerator.GenerateFromPrompt(lastUserDescription, () =>
            {
                playerImageReady = true;
                TryStartBattle();
            });
        }
        else
        {
            Debug.LogWarning("playerImageGenerator is not assigned in BattleManager!");
        }

        playerReady = true;
        TryStartBattle();
    }

    private async void OnEnemyMonsterGenerated(MonsterGenerator.MonsterData monster)
    {
        Debug.Log($"Generated Enemy Monster: {monster.monsterName}");
        Debug.Log($"Type: {monster.primaryType}/{monster.secondaryType}");
        Debug.Log($"Image Prompt: {monster.imagePrompt}");

        enemyMonster = monster;

        // Await the LLM picking the background based on context asynchronously
        await SelectBackgroundWithLLM(monster);

        if (battleUIManager != null)
        {
            battleUIManager.UpdateEnemyMonsterInfo(enemyMonster);
        }

        if (enemyImageGenerator != null)
        {
            enemyImageGenerator.GenerateMonsterImage(enemyMonster, () =>
            {
                enemyImageReady = true;
                TryStartBattle();
            });
        }
        else
        {
            Debug.LogWarning("enemyImageGenerator is not assigned in BattleManager!");
        }

        // Technically enemy may not be FULLY ready since image gen is async via callback
        // But logic relies on TryStartBattle checking the flags, so this acts as standard state progression
        enemyReady = true;
        TryStartBattle();
    }

    private async Task SelectBackgroundWithLLM(MonsterGenerator.MonsterData monster)
    {
        if (backgroundController == null || chatBot == null || chatBot.llmAgent == null) 
        {
            backgroundController?.SetBackground(0); // Fallback
            return;
        }

        string bgDescriptions = backgroundController.GetBackgroundDescriptions();
        string prompt = $@"You need to select a battle environment for the following monster:
                           Monster Name: {monster.monsterName}
                           Type: {monster.primaryType}/{monster.secondaryType}
                           Appearance: {monster.imagePrompt}

                           Available environments: {bgDescriptions}
                           Based on the monster's appearance and type, pick the most fitting environment.
                           Respond ONLY with the integer index inside brackets (e.g., [0], [1], or [2]).
                           Do not provide any other text.";

        // Store the existing JSON-enforced monster generation prompt
        string originalSystemPrompt = chatBot.llmAgent.systemPrompt;
        
        try
        {
            // Clear the strict JSON rules so the LLM knows it's just picking a map index
            chatBot.llmAgent.systemPrompt = "You are a helpful environment selection assistant.";
            
            string response = await chatBot.llmAgent.Chat(prompt, callback: null, completionCallback: null, addToHistory: false);
            Debug.Log($"Background LLM Response: {response}");
            
            // Extract the number explicitly wrapped in brackets mapping to the rule
            System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(response, @"\[(\d+)\]");
            if (match.Success && int.TryParse(match.Groups[1].Value, out int index))
            {
                backgroundController.SetBackground(index);
            }
            else
            {
                // Fallback attempt: if it forgot brackets, check if it just printed a standalone number
                System.Text.RegularExpressions.Match backupMatch = System.Text.RegularExpressions.Regex.Match(response, @"\d+");
                if (backupMatch.Success && int.TryParse(backupMatch.Value, out int backupIndex))
                {
                    backgroundController.SetBackground(backupIndex);
                }
                else
                {
                    backgroundController.SetBackground(0); // Fallback
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Background selection failed: {e.Message}");
            backgroundController.SetBackground(0); // Fallback
        }
        finally
        {
            // Always ensure we restore the JSON generation prompt for the next time it has to build a monster!
            chatBot.llmAgent.systemPrompt = originalSystemPrompt;
        }
    }

    private async void GenerateRandomEnemyMonster()
    {

        string enemyPrompt = monsterGenerator.GenerateRandomEnemyPrompt();
        Debug.Log($"Generating enemy with prompt: {enemyPrompt}");

        if (chatBot != null && chatBot.llmAgent != null)
        {
            try
            {
                string response = await chatBot.llmAgent.Chat(
                    enemyPrompt,
                    callback: null,
                    completionCallback: null,
                    addToHistory: false
                );

                if (!string.IsNullOrEmpty(response))
                {
                    MonsterGenerator.MonsterData monster = monsterGenerator.ParseMonsterFromJSON(response);
                    if (monster != null)
                        OnEnemyMonsterGenerated(monster);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to generate enemy monster: {e.Message}");
            }
        }
    }

    private void TryStartBattle()
    {
        if (!playerReady || !enemyReady || !playerImageReady || !enemyImageReady)
        {
            Debug.Log($"[TryStartBattle] Not ready — player:{playerReady} enemy:{enemyReady} playerImg:{playerImageReady} enemyImg:{enemyImageReady}");
            return;
        }

        isBattleActive = true;
        isPlayerTurn = true;
        battleLoadingPanel?.SetActive(false);
        chatPanel.SetActive(false);
        battlePanel.SetActive(true);
        battleUIManager?.EnableMoveButtons(true);
        battleUIManager?.UpdateMoveButtonColors();
        battleUIManager?.ShowBattleLog("The battle has begun!");
        Debug.Log("Battle is ready to begin! Player's turn.");
    }

    public void ExecutePlayerMove(int moveIndex)
    {
        if (!isBattleActive || !isPlayerTurn || playerMonster == null || enemyMonster == null)
        {
            Debug.LogWarning("Cannot execute move right now");
            return;
        }

        if (moveIndex < 0 || moveIndex >= playerMonster.moves.Length)
        {
            Debug.LogError($"Invalid move index: {moveIndex}");
            return;
        }

        MonsterGenerator.MoveData move = playerMonster.moves[moveIndex];
        StartCoroutine(ExecutePlayerMoveCoroutine(move));
    }

    private IEnumerator ExecutePlayerMoveCoroutine(MonsterGenerator.MoveData move)
    {
        isPlayerTurn = false;
        battleUIManager?.EnableMoveButtons(false);

        // Check status effects that prevent action
        if (playerMonster.currentStatus == MonsterGenerator.StatusEffect.Frozen)
        {
            if (UnityEngine.Random.value > 0.5f)
            {
                battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} is frozen solid!");
                yield return new WaitForSeconds(1.5f);
                ExecuteEnemyTurn();
                yield break;
            }
            else
            {
                battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} thawed out!");
                playerMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                battleUIManager?.UpdatePlayerMonsterInfo(playerMonster);
                yield return new WaitForSeconds(1.5f);
            }
        }
        else if (playerMonster.currentStatus == MonsterGenerator.StatusEffect.Paralyzed)
        {
            if (UnityEngine.Random.value > 0.5f)
            {
                battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} is paralyzed and can't move!");
                yield return new WaitForSeconds(1.5f);
                ExecuteEnemyTurn();
                yield break;
            }
            else
            {
                battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} overcame paralysis!");
                playerMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                battleUIManager?.UpdatePlayerMonsterInfo(playerMonster);
                yield return new WaitForSeconds(1.5f);
            }
        }
        else if (playerMonster.currentStatus == MonsterGenerator.StatusEffect.Asleep)
        {
            if (UnityEngine.Random.value > 0.5f)
            {
                battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} is fast asleep!");
                yield return new WaitForSeconds(1.5f);
                ExecuteEnemyTurn();
                yield break;
            }
            else
            {
                battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} woke up!");
                playerMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                battleUIManager?.UpdatePlayerMonsterInfo(playerMonster);
                yield return new WaitForSeconds(1.5f);
            }
        }
        else if (playerMonster.currentStatus == MonsterGenerator.StatusEffect.Stunned)
        {
            if (UnityEngine.Random.value > 0.5f)
            {
                int selfDamage = Mathf.RoundToInt(playerMonster.attack * 0.5f);
                playerMonster.currentHp = Mathf.Max(0, playerMonster.currentHp - selfDamage);
                battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} hurt itself in confusion! {selfDamage} damage!");
                battleUIManager?.UpdatePlayerMonsterInfo(playerMonster);
                playerMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                yield return new WaitForSeconds(1.5f);

                if (playerMonster.currentHp <= 0)
                {
                    EndBattle(false);
                    yield break;
                }

                ExecuteEnemyTurn();
                yield break;
            }
            else
            {
                battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} snapped out of confusion!");
                playerMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                battleUIManager?.UpdatePlayerMonsterInfo(playerMonster);
                yield return new WaitForSeconds(1.5f);
            }
        }

        Debug.Log($"{playerMonster.monsterName} uses {move.moveName}!");

        if (UnityEngine.Random.Range(0, 100) > move.accuracy)
        {
            Debug.Log($"{move.moveName} missed!");
            battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} used {move.moveName}, but it missed!");
            yield return new WaitForSeconds(2.5f);
            ExecuteEnemyTurn();
            yield break;
        }

        switch (move.moveCategory)
        {
            case "Damage":
                ExecuteDamageMove(playerMonster, enemyMonster, move, true);
                break;
            case "Heal":
                ExecuteHealMove(playerMonster, move, true);
                break;
            case "Buff":
                ExecuteBuffMove(playerMonster, move, true);
                break;
            case "Debuff":
                ExecuteDebuffMove(enemyMonster, move, true);
                break;
        }

        battleUIManager?.UpdatePlayerMonsterInfo(playerMonster);
        battleUIManager?.UpdateEnemyMonsterInfo(enemyMonster);

        if (enemyMonster.currentHp <= 0)
        {
            EndBattle(true);
            yield break;
        }

        yield return new WaitForSeconds(2.5f);
        ExecuteEnemyTurn();
    }

    private void ExecuteDamageMove(MonsterGenerator.MonsterData attacker, MonsterGenerator.MonsterData defender, MonsterGenerator.MoveData move, bool isPlayer)
    {
        int effectiveAttack = attacker.attack + attacker.attackModifier;
        int effectiveDefense = defender.defense + defender.defenseModifier;

        float damageMultiplier = (float)effectiveAttack / (effectiveAttack + effectiveDefense);
        int baseDamage = Mathf.RoundToInt(move.power * damageMultiplier);

        // Calculate type effectiveness
        float typeEffectiveness = 1.0f;
        
        // Check against primary type
        typeEffectiveness *= MonsterGenerator.GetTypeEffectiveness(move.moveType, defender.primaryType);
        
        // Check against secondary type if it exists
        if (!string.IsNullOrEmpty(defender.secondaryType) && defender.secondaryType != "None")
        {
            typeEffectiveness *= MonsterGenerator.GetTypeEffectiveness(move.moveType, defender.secondaryType);
        }

        // Apply type effectiveness to damage
        int damage = Mathf.RoundToInt(baseDamage * typeEffectiveness);
        damage = Mathf.Max(1, damage); // Minimum 1 damage

        defender.currentHp = Mathf.Max(0, defender.currentHp - damage);

        // Build message with type effectiveness
        string message = $"{attacker.monsterName} used {move.moveName}! Dealt {damage} damage!";
        
        if (typeEffectiveness >= 2.0f)
        {
            message += " It's super effective!";
        }
        else if (typeEffectiveness > 1.0f)
        {
            message += " It's effective!";
        }
        else if (typeEffectiveness <= 0.5f)
        {
            message += " It's not very effective...";
        }
        else if (typeEffectiveness < 1.0f)
        {
            message += " It's not that effective...";
        }

        Debug.Log(message);
        battleUIManager?.ShowBattleLog(message);

        // Check for status effect (only if defender doesn't have a status)
        if (defender.currentStatus == MonsterGenerator.StatusEffect.None &&
            !string.IsNullOrEmpty(move.effect) &&
            move.effect != "None" &&
            UnityEngine.Random.value > 0.7f)
        {
            ApplyStatusEffect(defender, move.effect);
        }
    }

    private void ExecuteHealMove(MonsterGenerator.MonsterData monster, MonsterGenerator.MoveData move, bool isPlayer)
    {
        int healAmount = move.power;
        int actualHeal = Mathf.Min(healAmount, monster.maxHp - monster.currentHp);
        monster.currentHp += actualHeal;

        string message = $"{monster.monsterName} used {move.moveName}! Restored {actualHeal} HP!";
        Debug.Log(message);
        battleUIManager?.ShowBattleLog(message);
    }

    private void ExecuteBuffMove(MonsterGenerator.MonsterData monster, MonsterGenerator.MoveData move, bool isPlayer)
    {
        string effect = move.effect.ToLower();

        if (effect.Contains("attack"))
        {
            monster.attackModifier += move.power;
            battleUIManager?.ShowBattleLog($"{monster.monsterName} used {move.moveName}! Attack increased by {move.power}!");
        }
        else if (effect.Contains("defense"))
        {
            monster.defenseModifier += move.power;
            battleUIManager?.ShowBattleLog($"{monster.monsterName} used {move.moveName}! Defense increased by {move.power}!");
        }
        else
        {
            int boost = move.power / 2;
            monster.attackModifier += boost;
            monster.defenseModifier += boost;
            battleUIManager?.ShowBattleLog($"{monster.monsterName} used {move.moveName}! Stats increased by {boost}!");
        }
    }

    private void ExecuteDebuffMove(MonsterGenerator.MonsterData target, MonsterGenerator.MoveData move, bool isPlayer)
    {
        string effect = move.effect.ToLower();

        if (effect.Contains("attack"))
        {
            target.attackModifier -= move.power;
            battleUIManager?.ShowBattleLog($"{target.monsterName}'s attack was lowered by {move.power}!");
        }
        else if (effect.Contains("defense"))
        {
            target.defenseModifier -= move.power;
            battleUIManager?.ShowBattleLog($"{target.monsterName}'s defense was lowered by {move.power}!");
        }
        else if (effect.Contains("paralyz"))
        {
            if (target.currentStatus == MonsterGenerator.StatusEffect.None)
            {
                target.currentStatus = MonsterGenerator.StatusEffect.Paralyzed;
                battleUIManager?.ShowBattleLog($"{target.monsterName} was paralyzed by {move.moveName}!");
            }
        }
        else if (effect.Contains("stun"))
        {
            if (target.currentStatus == MonsterGenerator.StatusEffect.None)
            {
                target.currentStatus = MonsterGenerator.StatusEffect.Stunned;
                battleUIManager?.ShowBattleLog($"{target.monsterName} was stunned by {move.moveName}!");
            }
        }
        else
        {
            int debuff = move.power / 2;
            target.attackModifier -= debuff;
            battleUIManager?.ShowBattleLog($"{target.monsterName} was weakened by {move.moveName}!");
        }
    }

    private void ApplyStatusEffect(MonsterGenerator.MonsterData target, string effect)
    {
        string effectLower = effect.ToLower();

        if (effectLower.Contains("burn"))
        {
            target.currentStatus = MonsterGenerator.StatusEffect.Burnt;
            battleUIManager?.ShowBattleLog($"{target.monsterName} was burnt!");
        }
        else if (effectLower.Contains("freeze") || effectLower.Contains("frozen"))
        {
            target.currentStatus = MonsterGenerator.StatusEffect.Frozen;
            battleUIManager?.ShowBattleLog($"{target.monsterName} was frozen!");
        }
        else if (effectLower.Contains("paralyz"))
        {
            target.currentStatus = MonsterGenerator.StatusEffect.Paralyzed;
            battleUIManager?.ShowBattleLog($"{target.monsterName} was paralyzed!");
        }
        else if (effectLower.Contains("sleep") || effectLower.Contains("asleep"))
        {
            target.currentStatus = MonsterGenerator.StatusEffect.Asleep;
            battleUIManager?.ShowBattleLog($"{target.monsterName} fell asleep!");
        }
        else if (effectLower.Contains("stun"))
        {
            target.currentStatus = MonsterGenerator.StatusEffect.Stunned;
            battleUIManager?.ShowBattleLog($"{target.monsterName} was stunned!");
        }
    }

    private void ExecuteEnemyTurn()
    {
        StartCoroutine(ExecuteEnemyTurnCoroutine());
    }

    private IEnumerator ExecuteEnemyTurnCoroutine()
    {
        if (!isBattleActive || enemyMonster == null || playerMonster == null)
            yield break;

        Debug.Log("Enemy's turn!");

        if (enemyMonster.currentStatus == MonsterGenerator.StatusEffect.Burnt)
        {
            int burnDamage = Mathf.RoundToInt(enemyMonster.maxHp * 0.1f);
            enemyMonster.currentHp = Mathf.Max(0, enemyMonster.currentHp - burnDamage);
            battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} lost {burnDamage} HP from burn!");
            battleUIManager?.UpdateEnemyMonsterInfo(enemyMonster);
            yield return new WaitForSeconds(1.5f);

            if (enemyMonster.currentHp <= 0)
            {
                EndBattle(true);
                yield break;
            }

            if (UnityEngine.Random.value > 0.5f)
            {
                enemyMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName}'s burn wore off!");
                battleUIManager?.UpdateEnemyMonsterInfo(enemyMonster);
                yield return new WaitForSeconds(1.5f);
            }
        }

        if (enemyMonster.currentStatus == MonsterGenerator.StatusEffect.Frozen)
        {
            if (UnityEngine.Random.value > 0.5f)
            {
                battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} is frozen solid!");
                yield return new WaitForSeconds(1.5f);
                StartPlayerTurn();
                yield break;
            }
            else
            {
                battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} thawed out!");
                enemyMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                battleUIManager?.UpdateEnemyMonsterInfo(enemyMonster);
                yield return new WaitForSeconds(1.5f);
            }
        }
        else if (enemyMonster.currentStatus == MonsterGenerator.StatusEffect.Paralyzed)
        {
            if (UnityEngine.Random.value > 0.5f)
            {
                battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} is paralyzed and can't move!");
                yield return new WaitForSeconds(1.5f);
                StartPlayerTurn();
                yield break;
            }
            else
            {
                battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} overcame paralysis!");
                enemyMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                battleUIManager?.UpdateEnemyMonsterInfo(enemyMonster);
                yield return new WaitForSeconds(1.5f);
            }
        }
        else if (enemyMonster.currentStatus == MonsterGenerator.StatusEffect.Asleep)
        {
            if (UnityEngine.Random.value > 0.5f)
            {
                battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} is fast asleep!");
                yield return new WaitForSeconds(1.5f);
                StartPlayerTurn();
                yield break;
            }
            else
            {
                battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} woke up!");
                enemyMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                battleUIManager?.UpdateEnemyMonsterInfo(enemyMonster);
                yield return new WaitForSeconds(1.5f);
            }
        }
        else if (enemyMonster.currentStatus == MonsterGenerator.StatusEffect.Stunned)
        {
            if (UnityEngine.Random.value > 0.5f)
            {
                int selfDamage = Mathf.RoundToInt(enemyMonster.attack * 0.5f);
                enemyMonster.currentHp = Mathf.Max(0, enemyMonster.currentHp - selfDamage);
                battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} hurt itself in confusion! {selfDamage} damage!");
                battleUIManager?.UpdateEnemyMonsterInfo(enemyMonster);
                enemyMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                yield return new WaitForSeconds(1.5f);

                if (enemyMonster.currentHp <= 0)
                {
                    EndBattle(true);
                    yield break;
                }

                StartPlayerTurn();
                yield break;
            }
            else
            {
                battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} snapped out of confusion!");
                enemyMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                battleUIManager?.UpdateEnemyMonsterInfo(enemyMonster);
                yield return new WaitForSeconds(1.5f);
            }
        }

        // --- LLM MOVE SELECTION LOGIC ---
        battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} is deciding what to do...");

        string prompt = $@"You are playing as {enemyMonster.monsterName} in a turn-based battle. 
        To win, you must deal enough damage to reduce the opponent's HP to 0, while also staying alive.
        Your stats - HP: {enemyMonster.currentHp}/{enemyMonster.maxHp}, 
                   Type: {enemyMonster.primaryType}/{enemyMonster.secondaryType}
        Opponent ({playerMonster.monsterName}) stats - 
              HP: {playerMonster.currentHp}/{playerMonster.maxHp}, 
            Type: {playerMonster.primaryType}/{playerMonster.secondaryType}

        Available moves:
        ";
        for (int i = 0; i < enemyMonster.moves.Length; i++)
        {
            var m = enemyMonster.moves[i];
            prompt += $"[{i}] {m.moveName} (Type: {m.moveType}, Category: {m.moveCategory}, Power: {m.power}, Acc: {m.accuracy}%, Effect: {m.effect})\n";
        }
        
        prompt += "\nSelect the smartest move based on types, health gaps, and strategic value. " +
                  "Do NOT use a healing move if your health is full and instead prioritise attack moves. " +
                  "Respond with ONLY the integer index inside the brackets (e.g., 0, 1, 2, or 3). " +
                  "Do NOT always use the best move. Mix it up a little. " +
                  "Do not provide any other text.";

        int moveIndex = UnityEngine.Random.Range(0, enemyMonster.moves.Length); // Fallback

        if (chatBot != null && chatBot.llmAgent != null)
        {
            Task<string> llmTask = chatBot.llmAgent.Chat(prompt, callback: null, completionCallback: null, addToHistory: false);
            
            // Wait for LLM to finish generating without blocking the main Unity thread
            yield return new WaitUntil(() => llmTask.IsCompleted);

            if (llmTask.Status == TaskStatus.RanToCompletion)
            {
                string response = llmTask.Result;
                Debug.Log($"LLM Response string: {response}");

                // Parse out the first number using Regex so we catch it even if the model outputs "I choose 2!"
                System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(response, @"\d+");
                if (match.Success)
                {
                    if (int.TryParse(match.Value, out int parsedIndex) && parsedIndex >= 0 && parsedIndex < enemyMonster.moves.Length)
                    {
                        moveIndex = parsedIndex;
                    }
                }
            }
            else
            {
                Debug.LogError($"LLM move selection task failed. Reverted to random move.");
            }
        }

        MonsterGenerator.MoveData move = enemyMonster.moves[moveIndex];
        // ---------------------------------

        Debug.Log($"{enemyMonster.monsterName} uses {move.moveName}!");

        if (UnityEngine.Random.Range(0, 100) > move.accuracy)
        {
            Debug.Log($"{move.moveName} missed!");
            battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} used {move.moveName}, but it missed!");
            yield return new WaitForSeconds(2.5f);
            StartPlayerTurn();
            yield break;
        }

        switch (move.moveCategory)
        {
            case "Damage":
                ExecuteDamageMove(enemyMonster, playerMonster, move, false);
                break;
            case "Heal":
                ExecuteHealMove(enemyMonster, move, false);
                break;
            case "Buff":
                ExecuteBuffMove(enemyMonster, move, false);
                break;
            case "Debuff":
                ExecuteDebuffMove(playerMonster, move, false);
                break;
        }

        battleUIManager?.UpdatePlayerMonsterInfo(playerMonster);
        battleUIManager?.UpdateEnemyMonsterInfo(enemyMonster);

        if (playerMonster.currentHp <= 0)
        {
            EndBattle(false);
            yield break;
        }

        yield return new WaitForSeconds(2.5f);
        StartPlayerTurn();
    }

    private void StartPlayerTurn()
    {
        if (!isBattleActive) return;
        StartCoroutine(StartPlayerTurnCoroutine());
    }

    private IEnumerator StartPlayerTurnCoroutine()
    {
        if (playerMonster.currentStatus == MonsterGenerator.StatusEffect.Burnt)
        {
            int burnDamage = Mathf.RoundToInt(playerMonster.maxHp * 0.1f);
            playerMonster.currentHp = Mathf.Max(0, playerMonster.currentHp - burnDamage);
            battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} lost {burnDamage} HP from burn!");
            battleUIManager?.UpdatePlayerMonsterInfo(playerMonster);
            yield return new WaitForSeconds(1.5f);

            if (playerMonster.currentHp <= 0)
            {
                EndBattle(false);
                yield break;
            }

            if (UnityEngine.Random.value > 0.5f)
            {
                playerMonster.currentStatus = MonsterGenerator.StatusEffect.None;
                battleUIManager?.ShowBattleLog($"{playerMonster.monsterName}'s burn wore off!");
                battleUIManager?.UpdatePlayerMonsterInfo(playerMonster);
                yield return new WaitForSeconds(1.5f);
            }
        }

        isPlayerTurn = true;
        battleUIManager?.EnableMoveButtons(true);
        Debug.Log("Player's turn!");
    }

    private void EndBattle(bool playerWon)
    {
        isBattleActive = false;
        lastBattleWon = playerWon;
        battleUIManager?.EnableMoveButtons(false);
        
        StartCoroutine(EndBattleCoroutine(playerWon));
    }

    private IEnumerator EndBattleCoroutine(bool playerWon)
    {
        yield return new WaitForSeconds(1.5f);

        newBattleButton?.SetActive(true);

        if (playerWon)
        {
            winCount++;
            if (winCounterText != null) winCounterText.text = $"Wins: {winCount}";
            Debug.Log($"{playerMonster.monsterName} wins!");
            battleUIManager?.ShowBattleLog($"{playerMonster.monsterName} wins the battle!");
        }
        else
        {
            Debug.Log($"{enemyMonster.monsterName} wins!");
            battleUIManager?.ShowBattleLog($"{enemyMonster.monsterName} wins the battle!");
        }
    }

    public void OnNewBattleClicked()
    {
        newBattleButton?.SetActive(false);

        if (lastBattleWon)
        {
            // Show loading screen within the battle view while new enemy generates
            battleLoadingPanel?.SetActive(true);

            // Reset player monster stats for the new battle
            playerMonster.currentHp = playerMonster.maxHp;
            playerMonster.currentStatus = MonsterGenerator.StatusEffect.None;
            playerMonster.attackModifier = 0;
            playerMonster.defenseModifier = 0;
            battleUIManager?.UpdatePlayerMonsterInfo(playerMonster);

            enemyReady = false;
            enemyImageReady = false;
            isBattleActive = false;
            GenerateRandomEnemyMonster();
        }
        else
        {
            // Full restart — reset win count and create everything fresh
            winCount = 0;
            if (winCounterText != null) winCounterText.text = "Wins: 0";

            playerReady = false;
            enemyReady = false;
            playerImageReady = false;
            enemyImageReady = false;
            isBattleActive = false;
            playerMonster = null;
            enemyMonster = null;
            battlePanel.SetActive(false);
            chatPanel.SetActive(true);
            chatBot?.ResetForNewPlayer();
            GenerateRandomEnemyMonster();
        }
    }
}