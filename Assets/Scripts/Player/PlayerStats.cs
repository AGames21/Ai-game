using System;
using UnityEngine;

// Survival vitals. Plain class ticked by GameManager.
public class PlayerStats
{
    public const float Max = 100f;

    public float Health = Max;
    public float Hunger = Max;
    public float Thirst = Max;

    public float hungerDecay = 0.10f;  // per second (~17 min full -> empty)
    public float thirstDecay = 0.14f;

    public event Action Died;

    bool dead;

    public void Tick(float dt)
    {
        if (dead) return;

        Hunger = Mathf.Max(0, Hunger - hungerDecay * dt);
        Thirst = Mathf.Max(0, Thirst - thirstDecay * dt);

        float starving = (Hunger <= 0 ? 1f : 0f) + (Thirst <= 0 ? 1.4f : 0f);
        if (starving > 0f) Damage(starving * dt, "starvation");

        // Gentle regen while well fed
        if (Hunger > 60f && Thirst > 60f && Health < Max)
        {
            Health = Mathf.Min(Max, Health + 0.6f * dt);
        }
    }

    public void Damage(float amount, string source)
    {
        if (dead || amount <= 0) return;
        Health = Mathf.Max(0, Health - amount);
        if (Health <= 0)
        {
            dead = true;
            Died?.Invoke();
        }
    }

    public void Eat(ItemDef def)
    {
        Hunger = Mathf.Clamp(Hunger + def.hunger, 0, Max);
        Thirst = Mathf.Clamp(Thirst + def.thirst, 0, Max);
        Health = Mathf.Clamp(Health + def.health, 1, Max);
    }

    public void DrinkWater(float amount)
    {
        Thirst = Mathf.Clamp(Thirst + amount, 0, Max);
    }

    public void ReviveAfterRespawn()
    {
        dead = false;
        Health = 60f;
        Hunger = Mathf.Max(Hunger, 35f);
        Thirst = Mathf.Max(Thirst, 35f);
    }
}
