using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BackgroundController : MonoBehaviour
{
    public RawImage backgroundImage;

    [Header("Background Sprites — one per type")]
    public Texture2D rock;      // Rocky Mountains
    public Texture2D electric;  // Powerplant
    public Texture2D shadow;    // Dark Forest
    public Texture2D nature;    // Dense Forest
    public Texture2D air;       // Cloud
    public Texture2D light;     // Grassy Plain
    public Texture2D poison;    // Sludge Deposit
    public Texture2D fire;      // Inside a Volcano
    public Texture2D water;     // Sandy Beach
    public Texture2D ice;       // Frozen Tundra

    private Dictionary<string, Texture2D> typeToSprite;

    void Awake()
    {
        typeToSprite = new Dictionary<string, Texture2D>
        {
            { "Rock",     rock },
            { "Electric", electric },
            { "Shadow",   shadow },
            { "Nature",   nature },
            { "Air",      air },
            { "Light",    light },
            { "Poison",   poison },
            { "Fire",     fire },
            { "Water",    water },
            { "Ice",      ice },
        };
    }

    public void SetBackgroundForMonster(string primaryType)
    {
        Texture2D selected = typeToSprite[primaryType];

        if (backgroundImage != null)
            backgroundImage.texture = selected;
    }

    private Texture2D Resolve(string type)
    {
        if (!string.IsNullOrEmpty(type) && type != "None" &&
            typeToSprite.TryGetValue(type, out Texture2D sprite))
            return sprite;
        return null;
    }
}