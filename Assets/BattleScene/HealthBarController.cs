using UnityEngine;
using UnityEngine.UI;

public class HealthBarController : MonoBehaviour
{
    public Image fill;
    public float changeSpeed;

    public float fillAmount { get; set; } = 1f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        fill.fillAmount = Mathf.Lerp(
            fill.fillAmount,
            fillAmount,
            changeSpeed * Time.deltaTime
        );
    }
}
