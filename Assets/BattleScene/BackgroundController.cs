using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class BackgroundController : MonoBehaviour
{
    [System.Serializable]
    public class BackgroundOption
    {
        public Texture2D backgroundTexture;
        [TextArea(2, 4)]
        public string description;
    }

    public RawImage backgroundImage;

    [Header("Available Backgrounds")]
    public List<BackgroundOption> backgrounds = new List<BackgroundOption>();

    public string GetBackgroundDescriptions()
    {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < backgrounds.Count; i++)
        {
            sb.AppendLine($"[{i}] - {backgrounds[i].description}");
        }
        return sb.ToString();
    }

    public void SetBackground(int index)
    {
        if (index >= 0 && index < backgrounds.Count)
        {
            if (backgroundImage != null)
                backgroundImage.texture = backgrounds[index].backgroundTexture;
            
            Debug.Log($"Background set to index: {index}");
        }
        else
        {
            Debug.LogWarning($"Background index {index} out of range.");
            // Fallback to the first element if bounds are off
            if (backgrounds.Count > 0 && backgroundImage != null)
                backgroundImage.texture = backgrounds[0].backgroundTexture;
        }
    }
}