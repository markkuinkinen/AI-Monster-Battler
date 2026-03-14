using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class BattleUIManager : MonoBehaviour
{
    public TextMeshProUGUI playerName;
    public TextMeshProUGUI playerHP;
    public TextMeshProUGUI playerStatus;
    public TextMeshProUGUI playerStats;

    public Button playerMove1Button;
    public Button playerMove2Button;
    public Button playerMove3Button;
    public Button playerMove4Button;

    public TextMeshProUGUI playerMove1;
    public TextMeshProUGUI playerMove2;
    public TextMeshProUGUI playerMove3;
    public TextMeshProUGUI playerMove4;

    public TextMeshProUGUI EnemyName;
    public TextMeshProUGUI EnemyHP;
    public TextMeshProUGUI EnemyType;
    public TextMeshProUGUI EnemyStatus;
    public TextMeshProUGUI enemyStats;
    public TextMeshProUGUI EnemyMove1;
    public TextMeshProUGUI EnemyMove2;
    public TextMeshProUGUI EnemyMove3;
    public TextMeshProUGUI EnemyMove4;

    public TextMeshProUGUI battleLog;
    public TextMeshProUGUI moveDescriptionText;

    public HealthBarController playerHealthBar;
    public HealthBarController enemyHealthBar;

    private BattleManager battleManager;
    private MonsterGenerator.MonsterData currentPlayerMonster;
    private MonsterGenerator.MonsterData currentEnemyMonster;

    private Color normalColor = Color.white;
    private Color effectiveColor = new Color(0.7f, 1f, 0.7f); // Light green
    private Color notEffectiveColor = new Color(1f, 0.7f, 0.7f); // Light red

    void Start()
    {
        EnableMoveButtons(false);
        ClearMoveDescription();
    }

    public void SetupMoveButtons(MonsterGenerator.MonsterData monster, BattleManager manager)
    {
        battleManager = manager;
        currentPlayerMonster = monster;

        // Wire up button clicks only - hover is handled by manually attached MoveButtonHover components
        if (playerMove1Button != null)
        {
            playerMove1Button.onClick.RemoveAllListeners();
            playerMove1Button.onClick.AddListener(() => OnMoveButtonClicked(0));
        }

        if (playerMove2Button != null)
        {
            playerMove2Button.onClick.RemoveAllListeners();
            playerMove2Button.onClick.AddListener(() => OnMoveButtonClicked(1));
        }

        if (playerMove3Button != null)
        {
            playerMove3Button.onClick.RemoveAllListeners();
            playerMove3Button.onClick.AddListener(() => OnMoveButtonClicked(2));
        }

        if (playerMove4Button != null)
        {
            playerMove4Button.onClick.RemoveAllListeners();
            playerMove4Button.onClick.AddListener(() => OnMoveButtonClicked(3));
        }
    }

    private void SetupHoverEvents(Button button, int moveIndex)
    {
        // Add or get the hover component
        MoveButtonHover hover = button.GetComponent<MoveButtonHover>();
        if (hover == null)
        {
            hover = button.gameObject.AddComponent<MoveButtonHover>();
        }
        // Initialize it with the correct index and manager reference
        hover.Initialize(moveIndex, this);
        //Debug.Log($"SetupHoverEvents: Initialized button with index {moveIndex}");
    }

    public void OnMoveHoverEnter(int moveIndex)
    {
        //Debug.Log($"OnMoveHoverEnter called with moveIndex: {moveIndex}");
        
        if (currentPlayerMonster == null)
        {
            //Debug.LogError("currentPlayerMonster is NULL!");
            return;
        }
        
        if (currentPlayerMonster.moves == null)
        {
            //Debug.LogError("currentPlayerMonster.moves is NULL!");
            return;
        }

       // Debug.Log($"currentPlayerMonster has {currentPlayerMonster.moves.Length} moves");

        if (moveIndex < 0 || moveIndex >= currentPlayerMonster.moves.Length)
        {
            //Debug.LogError($"Invalid moveIndex: {moveIndex}, moves length: {currentPlayerMonster.moves.Length}");
            return;
        }

        MonsterGenerator.MoveData move = currentPlayerMonster.moves[moveIndex];
        //Debug.Log($"Move data: {move.moveName}, Type: {move.moveType}, Power: {move.power}");
        ShowMoveDescription(move);
    }

    private void ShowMoveDescription(MonsterGenerator.MoveData move)
    {
        if (moveDescriptionText == null)
        {
            Debug.LogError("moveDescriptionText TextMeshPro field is NULL! Assign it in the Inspector!");
            return;
        }
        
        if (move == null)
        {
            Debug.LogError("move is NULL!");
            return;
        }

        string description = "";
        
        // Use the LLM-generated description if available
        if (!string.IsNullOrEmpty(move.description))
        {
            description += $"\n{move.description}";
        }
        else if (!string.IsNullOrEmpty(move.effect) && move.effect != "None")
        {
            // Fallback to effect if no description
            description += $"\nEffect: {move.effect}";
        }

        //Debug.Log($"Setting description text to:\n{description}");
        moveDescriptionText.text = description;
    }

    public void OnMoveHoverExit()
    {
        ClearMoveDescription();
    }

    private void ClearMoveDescription()
    {
        if (moveDescriptionText != null)
        {
            moveDescriptionText.text = "";
        }
    }

    private void OnMoveButtonClicked(int moveIndex)
    {
        if (battleManager != null)
        {
            battleManager.ExecutePlayerMove(moveIndex);
        }
    }

    public void EnableMoveButtons(bool enabled)
    {
        if (playerMove1Button != null) playerMove1Button.interactable = enabled;
        if (playerMove2Button != null) playerMove2Button.interactable = enabled;
        if (playerMove3Button != null) playerMove3Button.interactable = enabled;
        if (playerMove4Button != null) playerMove4Button.interactable = enabled;
    }

    public void ShowBattleLog(string message)
    {
        if (battleLog != null)
        {
            battleLog.text = message;
            Debug.Log($"Battle Log: {message}");
        }
    }

    public void UpdatePlayerMonsterInfo(MonsterGenerator.MonsterData monster)
    {
        if (monster == null)
        {
            Debug.LogWarning("Cannot update player UI with null monster data");
            return;
        }

        currentPlayerMonster = monster;

        if (playerName != null)
            playerName.text = monster.monsterName;

        if (playerHP != null)
            playerHP.text = $"HP: {monster.currentHp}/{monster.maxHp}";

        if (playerHealthBar != null && monster.maxHp > 0)
            playerHealthBar.fillAmount = (float)monster.currentHp / monster.maxHp;

        // Display attack and defense stats
        if (playerStats != null)
        {
            int effectiveAttack = monster.attack + monster.attackModifier;
            int effectiveDefense = monster.defense + monster.defenseModifier;
            playerStats.text = $"ATK: {effectiveAttack}\nDEF: {effectiveDefense}";
        }

        if (playerStatus != null)
        {
            if (monster.currentStatus != MonsterGenerator.StatusEffect.None)
            {
                playerStatus.text = $"Status: {monster.currentStatus}";
                playerStatus.color = GetStatusColor(monster.currentStatus);
            }
            else
            {
                playerStatus.text = "";
            }
        }

        if (monster.moves != null && monster.moves.Length >= 4)
        {
            if (playerMove1 != null)
                playerMove1.text = FormatMove(monster.moves[0]);
            
            if (playerMove2 != null)
                playerMove2.text = FormatMove(monster.moves[1]);
            
            if (playerMove3 != null)
                playerMove3.text = FormatMove(monster.moves[2]);
            
            if (playerMove4 != null)
                playerMove4.text = FormatMove(monster.moves[3]);
        }
        else
        {
            Debug.LogWarning($"Monster has {monster.moves?.Length ?? 0} moves, expected 4");
        }

        // Update button colors based on type effectiveness
        UpdateMoveButtonColors();
    }

    public void UpdateEnemyMonsterInfo(MonsterGenerator.MonsterData monster)
    {
        Debug.Log($"UpdateEnemyMonsterInfo called with monster: {monster?.monsterName ?? "NULL"}");
        
        if (monster == null)
        {
            Debug.LogWarning("Cannot update enemy UI with null monster data");
            return;
        }

        currentEnemyMonster = monster;

        if (EnemyName != null)
            EnemyName.text = monster.monsterName;

        if (EnemyHP != null)
            EnemyHP.text = $"HP: {monster.currentHp}/{monster.maxHp}";

        if (enemyHealthBar != null && monster.maxHp > 0)
            enemyHealthBar.fillAmount = (float)monster.currentHp / monster.maxHp;

        if (enemyStats != null)
        {
            int effectiveAttack = monster.attack + monster.attackModifier;
            int effectiveDefense = monster.defense + monster.defenseModifier;
            enemyStats.text = $"ATK: {effectiveAttack}\nDEF: {effectiveDefense}";
        }

        if (EnemyStatus != null)
        {
            if (monster.currentStatus != MonsterGenerator.StatusEffect.None)
            {
                EnemyStatus.text = $"Status: {monster.currentStatus}";
                EnemyStatus.color = GetStatusColor(monster.currentStatus);
            }
            else
            {
                EnemyStatus.text = "";
            }
        }

        if (monster.moves != null && monster.moves.Length >= 4)
        {
            if (EnemyMove1 != null)
                EnemyMove1.text = FormatMove(monster.moves[0]);

            if (EnemyMove2 != null)
                EnemyMove2.text = FormatMove(monster.moves[1]);

            if (EnemyMove3 != null)
                EnemyMove3.text = FormatMove(monster.moves[2]);

            if (EnemyMove4 != null)
                EnemyMove4.text = FormatMove(monster.moves[3]);
        }
        else
        {
            Debug.LogWarning($"Monster has {monster.moves?.Length ?? 0} moves, expected 4");
        }

        if (string.IsNullOrEmpty(monster.secondaryType) || monster.secondaryType == "None")
        {
            if (EnemyType != null)
                EnemyType.text = $"Type: {monster.primaryType}";
        }
        else
        {
            if (EnemyType != null)
                EnemyType.text = $"Type: {monster.primaryType} / {monster.secondaryType}";
        }

        // Update button colors based on type effectiveness
        UpdateMoveButtonColors();
    }

    public void UpdateMoveButtonColors()
    {
        Debug.Log("UpdateMoveButtonColors called");
        
        if (currentPlayerMonster == null)
        {
            Debug.LogWarning("UpdateMoveButtonColors: currentPlayerMonster is NULL");
            return;
        }
        
        if (currentEnemyMonster == null)
        {
            Debug.LogWarning("UpdateMoveButtonColors: currentEnemyMonster is NULL");
            return;
        }

        if (currentPlayerMonster.moves == null || currentPlayerMonster.moves.Length < 4)
        {
            Debug.LogWarning($"UpdateMoveButtonColors: Player moves invalid (moves: {currentPlayerMonster.moves?.Length ?? 0})");
            return;
        }

        Debug.Log("UpdateMoveButtonColors: All checks passed, updating button colors...");

        // Update each button color based on move effectiveness
        UpdateButtonColor(playerMove1Button, currentPlayerMonster.moves[0]);
        UpdateButtonColor(playerMove2Button, currentPlayerMonster.moves[1]);
        UpdateButtonColor(playerMove3Button, currentPlayerMonster.moves[2]);
        UpdateButtonColor(playerMove4Button, currentPlayerMonster.moves[3]);
        
        Debug.Log("UpdateMoveButtonColors: Complete");
    }

    private void UpdateButtonColor(Button button, MonsterGenerator.MoveData move)
    {
        if (button == null || move == null)
            return;

        // Only color code damage moves
        if (move.moveCategory != "Damage")
        {
            SetButtonColor(button, normalColor);
            return;
        }

        // Calculate type effectiveness
        float typeEffectiveness = 1.0f;
        
        typeEffectiveness *= MonsterGenerator.GetTypeEffectiveness(move.moveType, currentEnemyMonster.primaryType);
        
        if (!string.IsNullOrEmpty(currentEnemyMonster.secondaryType) && currentEnemyMonster.secondaryType != "None")
        {
            typeEffectiveness *= MonsterGenerator.GetTypeEffectiveness(move.moveType, currentEnemyMonster.secondaryType);
        }

        Debug.Log($"Move {move.moveName} ({move.moveType}) vs {currentEnemyMonster.primaryType}/{currentEnemyMonster.secondaryType}: {typeEffectiveness}x effectiveness");

        // Set button color based on effectiveness
        if (typeEffectiveness > 1.0f)
        {
            Debug.Log($"Setting {button.name} to GREEN (effective)");
            SetButtonColor(button, effectiveColor);
        }
        else if (typeEffectiveness < 1.0f)
        {
            Debug.Log($"Setting {button.name} to RED (not effective)");
            SetButtonColor(button, notEffectiveColor);
        }
        else
        {
            Debug.Log($"Setting {button.name} to WHITE (neutral)");
            SetButtonColor(button, normalColor);
        }
    }

    private void SetButtonColor(Button button, Color color)
    {
        // Update ColorBlock
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = color * 1.2f; // Slightly brighter on hover
        colors.pressedColor = color * 0.8f; // Slightly darker when pressed
        colors.selectedColor = color;
        colors.disabledColor = color * 0.5f;
        button.colors = colors;

        // Also directly set the image color as a backup
        Image buttonImage = button.GetComponent<Image>();
        if (buttonImage != null)
        {
            buttonImage.color = color;
            Debug.Log($"Set {button.name} image color to {color}");
        }
        else
        {
            Debug.LogWarning($"{button.name} doesn't have an Image component!");
        }
    }

    private string FormatMove(MonsterGenerator.MoveData move)
    {
        if (move == null) return "---";

        string returnString = "";

        string categoryIcon = move.moveCategory switch
        {
            "Damage" => returnString = $"{move.moveName}\n{move.moveType} | Damage: {move.power} | Acc: {move.accuracy}%",
            "Heal" => returnString = $"{move.moveName}\n{move.moveType} | Amount: {move.power}",
            "Buff" => returnString = $"{move.moveName}\n {move.effect}",
            "Debuff" => returnString = $"{move.moveName}\n{move.moveType} | Effect: {move.effect}",
            _ => "?"

        };

        return returnString;
    }

    private Color GetStatusColor(MonsterGenerator.StatusEffect status)
    {
        return status switch
        {
            MonsterGenerator.StatusEffect.Burnt => new Color(1f, 0.4f, 0f), // Orange
            MonsterGenerator.StatusEffect.Frozen => new Color(0.5f, 0.9f, 1f), // Light blue
            MonsterGenerator.StatusEffect.Paralyzed => new Color(1f, 1f, 0f), // Yellow
            MonsterGenerator.StatusEffect.Asleep => new Color(0.6f, 0.4f, 0.8f), // Purple
            MonsterGenerator.StatusEffect.Stunned => new Color(1f, 0.8f, 0f), // Gold
            _ => Color.white
        };
    }

    void Update()
    {
        
    }
}

