
using UnityEngine;
using UnityEngine.UI;

public class HealthBarAnimator : MonoBehaviour
{
    [Header("Движение хп")]
    [SerializeField] private Slider mainSlider;
    [SerializeField] private Slider delayedSlider;

    [Header("Анимация урона")]
    [SerializeField] private float damageDelay = 0.25f;
    [SerializeField] private float damageSpeed = 0.55f;

    [Header("Лечение анимация")]
    [SerializeField] private float healingSpeed = 2f;

    private float targetHealth;
    private float displayedHealth;
    private float delayedHealth;

    private float delayTimer;

    private bool initialized;


    private void Awake()
    {
        if (mainSlider == null || delayedSlider == null)
        {
            Debug.LogError(
                "HealthBarAnimator: Assign both health sliders!",
                this
            );

            enabled = false;
            return;
        }

        mainSlider.interactable = false;
        delayedSlider.interactable = false;
    }


    public void SetHealth(int current, int max)
    {
        float newHealth = max > 0
            ? Mathf.Clamp01(current / (float)max)
            : 0f;

        if (!initialized)
        {
            targetHealth = newHealth;
            displayedHealth = newHealth;
            delayedHealth = newHealth;

            mainSlider.SetValueWithoutNotify(newHealth);
            delayedSlider.SetValueWithoutNotify(newHealth);

            initialized = true;
            return;
        }

        // Damage: delayed bar waits before following.
        if (newHealth < targetHealth)
        {
            delayTimer = damageDelay;
        }
        else
        {
            // Healing: delayed bar follows immediately.
            delayTimer = 0f;
        }

        targetHealth = newHealth;
    }


    private void Update()
    {
        if (!initialized)
            return;

        float delta = Time.unscaledDeltaTime;

        // Main bar smoothly follows actual HP.
        displayedHealth = Mathf.MoveTowards(
            displayedHealth,
            targetHealth,
            2.5f * delta
        );

        mainSlider.SetValueWithoutNotify(displayedHealth);


        // Delayed bar after damage.
        if (delayedHealth > displayedHealth)
        {
            if (delayTimer > 0f)
            {
                delayTimer -= delta;
            }
            else
            {
                delayedHealth = Mathf.MoveTowards(
                    delayedHealth,
                    displayedHealth,
                    damageSpeed * delta
                );
            }
        }
        // Delayed bar after healing.
        else if (delayedHealth < displayedHealth)
        {
            delayedHealth = Mathf.MoveTowards(
                delayedHealth,
                displayedHealth,
                healingSpeed * delta
            );
        }

        delayedSlider.SetValueWithoutNotify(delayedHealth);
    }
}
