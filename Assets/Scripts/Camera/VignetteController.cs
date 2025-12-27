using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Player;
using System.Collections;
using Unity.VisualScripting;

public class VignetteCotroller : MonoBehaviour
{
    private Volume volume;
    private Vignette vignette;
    public PlayerController playerController;
    private int currHealth = -1;
    void Start()
    {
        volume = GetComponent<Volume>();
        if (volume.profile.TryGet(out vignette))
        {
            
        }
    }

    void Update()
    {
        if (playerController.health < currHealth)
        {
            Debug.Log("player health: " + playerController.health + " currhealth: " + currHealth);
            vignette.intensity.value = 0.6f;
            StartCoroutine(FadeOutVignette());
        }
        currHealth = playerController.health;
    }

    IEnumerator FadeOutVignette()
    {
        float startIntensity = vignette.intensity.value;
        float timer = 0f;

        while (timer < 0.5f)
        {
            timer += Time.deltaTime;
            float newIntensity = Mathf.Lerp(startIntensity, 0f, timer / 0.5f);
            vignette.intensity.value = newIntensity;
            yield return null;
        }

        vignette.intensity.value = 0f;
    }
}
