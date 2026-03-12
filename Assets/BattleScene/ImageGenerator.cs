using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class ImageGenerator : MonoBehaviour
{
    [Header("OpenAI")]
    [SerializeField] private string apiKey;
    [SerializeField] private string model = "gpt-image-1";
    [SerializeField] private string size = "1024x1024";
    [SerializeField] private string quality = "low";
    [SerializeField]
    [TextArea(2, 6)]
    private string promptPrefix = "";
        //"A polished creature portrait for a battle game UI, centered, highly readable silhouette, clean background.";

    [Header("Target UI")]
    [SerializeField] private RawImage targetRawImage;
    [SerializeField] private Image targetImage;
    [SerializeField] private bool preserveAspect = true;

    [Header("Debug")]
    [SerializeField] private bool logResponseJson = true;

    private const string ImagesEndpoint = "https://api.openai.com/v1/images/generations";

    private Coroutine activeRequest;
    private Texture2D currentTexture;
    private Sprite currentSprite;
    private Action onImageComplete;

    private void Start()
    {
        if (targetRawImage == null && targetImage == null)
        {
            Debug.LogError($"[ImageGenerator:{gameObject.name}] No target UI image assigned in the Inspector! " +
                           "Assign either targetRawImage or targetImage.");
        }
    }

    public void GenerateFromPrompt(string prompt, Action onComplete = null)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            Debug.LogWarning($"[ImageGenerator:{gameObject.name}] Image prompt is empty.");
            return;
        }

        if (activeRequest != null)
        {
            StopCoroutine(activeRequest);
        }

        onImageComplete = onComplete;
        activeRequest = StartCoroutine(GenerateImageCoroutine(BuildPrompt(prompt)));
    }

    public void GenerateMonsterImage(MonsterGenerator.MonsterData monster, Action onComplete = null)
    {
        if (monster == null)
        {
            Debug.LogWarning($"[ImageGenerator:{gameObject.name}] Cannot generate image for a null monster.");
            return;
        }

        if (string.IsNullOrWhiteSpace(monster.imagePrompt))
        {
            Debug.LogWarning($"[ImageGenerator:{gameObject.name}] Monster '{monster.monsterName}' has an empty imagePrompt!");
            return;
        }

        Debug.Log($"[ImageGenerator:{gameObject.name}] Generating image for {monster.monsterName}");
        GenerateFromPrompt(monster.imagePrompt, onComplete);
    }

    private IEnumerator GenerateImageCoroutine(string prompt)
    {
        string resolvedApiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(resolvedApiKey))
        {
            Debug.LogError($"[ImageGenerator:{gameObject.name}] OpenAI API key is missing!");
            activeRequest = null;
            yield break;
        }

        // gpt-image-1 always returns b64_json and does not accept response_format.
        // dall-e-2 / dall-e-3 support response_format:"url" or "b64_json".
        bool useBase64 = model == "gpt-image-1";

        string json;
        if (useBase64)
        {
            var payload = new ImageGenerationRequestBase64 { model = model, prompt = prompt, n = 1, size = size, quality = quality };
            Debug.Log("did the medium");
            json = JsonUtility.ToJson(payload);
        }
        else
        {
            var payload = new ImageGenerationRequestUrl { model = model, prompt = prompt, n = 1, size = size, response_format = "url" };
            Debug.Log("did not do the medium");
            json = JsonUtility.ToJson(payload);
        }

        Debug.Log($"[ImageGenerator:{gameObject.name}] Request payload: {json}");

        byte[] body = Encoding.UTF8.GetBytes(json);

        using UnityWebRequest request = new UnityWebRequest(ImagesEndpoint, UnityWebRequest.kHttpVerbPOST);
        request.uploadHandler = new UploadHandlerRaw(body);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + resolvedApiKey);

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[ImageGenerator:{gameObject.name}] Request failed ({request.responseCode}): {request.error}\n{request.downloadHandler.text}");
            activeRequest = null;
            yield break;
        }

        string responseText = request.downloadHandler.text;

        if (logResponseJson)
        {
            Debug.Log($"[ImageGenerator:{gameObject.name}] Response JSON: {responseText}");
        }

        ImageGenerationResponse response;
        try
        {
            response = JsonUtility.FromJson<ImageGenerationResponse>(responseText);
        }
        catch (Exception e)
        {
            Debug.LogError($"[ImageGenerator:{gameObject.name}] Failed to parse response: {e.Message}\n{responseText}");
            activeRequest = null;
            yield break;
        }

        if (response == null || response.data == null || response.data.Length == 0)
        {
            Debug.LogError($"[ImageGenerator:{gameObject.name}] No image data in response.\n{responseText}");
            activeRequest = null;
            yield break;
        }

        ImageResult firstImage = response.data[0];

        if (!string.IsNullOrEmpty(firstImage.b64_json))
        {
            Debug.Log($"[ImageGenerator:{gameObject.name}] Decoding base64 image...");
            byte[] imageBytes;
            try
            {
                imageBytes = Convert.FromBase64String(firstImage.b64_json);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ImageGenerator:{gameObject.name}] Failed to decode base64: {e.Message}");
                activeRequest = null;
                yield break;
            }

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(imageBytes))
            {
                Destroy(texture);
                Debug.LogError($"[ImageGenerator:{gameObject.name}] Failed to load image bytes into Texture2D.");
                activeRequest = null;
                yield break;
            }

            ApplyTexture(texture);
        }
        else if (!string.IsNullOrEmpty(firstImage.url))
        {
            Debug.Log($"[ImageGenerator:{gameObject.name}] Downloading from URL: {firstImage.url}");
            yield return StartCoroutine(DownloadTextureCoroutine(firstImage.url));
        }
        else
        {
            Debug.LogError($"[ImageGenerator:{gameObject.name}] Response had neither b64_json nor url.\n{responseText}");
        }

        activeRequest = null;
    }

    private IEnumerator DownloadTextureCoroutine(string url)
    {
        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[ImageGenerator:{gameObject.name}] Failed to download image: {request.error}");
            yield break;
        }

        Texture2D texture = DownloadHandlerTexture.GetContent(request);
        Debug.Log($"[ImageGenerator:{gameObject.name}] Download complete, applying texture.");
        ApplyTexture(texture);
    }

    private void ApplyTexture(Texture2D texture)
    {
        ReleaseGeneratedAssets();
        currentTexture = texture;

        if (targetRawImage != null)
        {
            targetRawImage.texture = currentTexture;
            Debug.Log($"[ImageGenerator:{gameObject.name}] Applied texture to RawImage.");
        }

        if (targetImage != null)
        {
            currentSprite = Sprite.Create(
                currentTexture,
                new Rect(0, 0, currentTexture.width, currentTexture.height),
                new Vector2(0.5f, 0.5f));

            targetImage.sprite = currentSprite;
            targetImage.preserveAspect = preserveAspect;
            Debug.Log($"[ImageGenerator:{gameObject.name}] Applied sprite to Image.");
        }

        if (targetRawImage == null && targetImage == null)
        {
            Debug.LogError($"[ImageGenerator:{gameObject.name}] Texture generated but no target UI assigned! " +
                           "Drag a RawImage or Image into the Inspector.");
        }

        onImageComplete?.Invoke();
        onImageComplete = null;
    }

    private string BuildPrompt(string prompt)
    {
        if (string.IsNullOrWhiteSpace(promptPrefix))
            return prompt.Trim();

        return $"{promptPrefix}\n\n{prompt.Trim()}";
    }

    private string ResolveApiKey()
    {
        if (!string.IsNullOrWhiteSpace(apiKey))
            return apiKey.Trim();

        return Environment.GetEnvironmentVariable("OPENAI_API_KEY");
    }

    private void ReleaseGeneratedAssets()
    {
        if (currentSprite != null)
        {
            Destroy(currentSprite);
            currentSprite = null;
        }

        if (currentTexture != null)
        {
            Destroy(currentTexture);
            currentTexture = null;
        }
    }

    private void OnDestroy()
    {
        ReleaseGeneratedAssets();
    }

    [Serializable]
    private class ImageGenerationRequestBase64
    {
        public string model;
        public string prompt;
        public int n;
        public string size;
        public string quality; // add this — "low" | "medium" | "high" | "auto"
    }

    [Serializable]
    private class ImageGenerationRequestUrl
    {
        public string model;
        public string prompt;
        public int n;
        public string size;
        public string response_format;
    }

    [Serializable]
    private class ImageGenerationResponse
    {
        public ImageResult[] data;
    }

    [Serializable]
    private class ImageResult
    {
        public string b64_json;
        public string url;
    }
}