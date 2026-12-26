using UnityEngine;

public partial class DefendableBuilding
{
    public void TakeDamage(float amount)
    {
        if (IsDestroyed || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0f);
        OnHealthChanged?.Invoke(this);

        if (CurrentHealth <= 0f)
        {
            IsDestroyed = true;
            StopRoundMarkerVfx();
            SetDestroyedStateVfxActive(true);
            OnDestroyed?.Invoke(this);
        }
    }

    public void RestoreFullHealth()
    {
        CurrentHealth = maxHealth;
        IsDestroyed = false;
        SetDestroyedStateVfxActive(false);
        OnHealthChanged?.Invoke(this);
    }
}
