using UnityEngine;
using UnityEngine.EventSystems;

public class MoveButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Assign these in Inspector")]
    public int moveIndex = 0;
    public BattleUIManager uiManager;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (uiManager != null)
        {
            uiManager.OnMoveHoverEnter(moveIndex);
        }
        else
        {
            Debug.LogWarning($"uiManager not assigned on {gameObject.name}!");
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        uiManager?.OnMoveHoverExit();
    }

    public void Initialize(int index, BattleUIManager manager)
    {
        moveIndex = index;
        uiManager = manager;
    }
}
