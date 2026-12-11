using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public float Armor = 0f;
    public float Health = 100f;
    public float HealthMax = 100f;
    private bool IsDead = false;
    public event Action OnDeath;

    public UiManager uiManager;

    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private PlayerHealthScreenEffect screenEffect;

    private void Awake()
    {
        if (screenEffect == null)
        {
            screenEffect = FindFirstObjectByType<PlayerHealthScreenEffect>();
        }
    }

    private void Start()
    {
        Health = HealthMax;
        if (uiManager != null)
        {
            uiManager.UpdateHp(Health, HealthMax);
        }
    }

    public void Damage(float Damage)
    {
#if UNITY_EDITOR
        if (DebugManager.Instance != null && DebugManager.Instance.godMode)
        {
            return;
        }
#endif

        if (IsDead || (uiManager != null && uiManager.IsRunOver)) return;

        Health -= Mathf.Max(1f, Damage - Armor);

        if (uiManager != null)
        {
            uiManager.UpdateHp(Health, HealthMax);
        }

        screenEffect?.TriggerHitBorder();

        if (Health <= 0)
        {
            Health = 0;
            Die();
            return;
        }

        GameAudio.Play("player_hit", 0.8f, 0.2f);
    }

    private void Die()
    {
        IsDead = true;

        if (playerInput != null)
        {
            playerInput.enabled = false;
        }

        OnDeath?.Invoke();
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;

        Health = Mathf.Min(Health + amount, HealthMax);

        if (uiManager != null)
        {
            uiManager.UpdateHp(Health, HealthMax);
        }
    }
}