using UnityEngine;

public class Level3Encounter2D : MonoBehaviour
{
    private CombatHealth2D[] phaseOneDemons = new CombatHealth2D[0];
    private CthulhuBoss2D cthulhuBoss;
    private CombatHealth2D cthulhuHealth;
    private CombatHud2D hud;
    private int remainingDemons;
    private bool phaseTwoStarted;

    public void Initialize(
        CombatHealth2D[] flyingDemons,
        CthulhuBoss2D boss,
        CombatHealth2D bossHealth,
        CombatHud2D combatHud)
    {
        phaseOneDemons = flyingDemons ?? new CombatHealth2D[0];
        cthulhuBoss = boss;
        cthulhuHealth = bossHealth;
        hud = combatHud;
        remainingDemons = 0;

        for (int i = 0; i < phaseOneDemons.Length; i++)
        {
            if (phaseOneDemons[i] != null && !phaseOneDemons[i].IsDead)
            {
                remainingDemons++;
                phaseOneDemons[i].Died += OnPhaseOneEnemyDied;
            }
        }

        if (remainingDemons == 0)
        {
            StartPhaseTwo();
        }
    }

    private void OnPhaseOneEnemyDied()
    {
        if (phaseTwoStarted)
        {
            return;
        }

        remainingDemons = Mathf.Max(0, remainingDemons - 1);
        if (remainingDemons > 0)
        {
            return;
        }

        StartPhaseTwo();
    }

    private void StartPhaseTwo()
    {
        if (phaseTwoStarted)
        {
            return;
        }

        phaseTwoStarted = true;

        if (hud != null && cthulhuHealth != null)
        {
            hud.EnterPhaseTwo("FASE 2 - REY DEMONIO: CTHULHU", cthulhuHealth);
        }

        if (cthulhuBoss != null)
        {
            cthulhuBoss.BeginPhaseTwoAppearance();
        }
    }

    private void OnDestroy()
    {
        for (int i = 0; i < phaseOneDemons.Length; i++)
        {
            if (phaseOneDemons[i] != null)
            {
                phaseOneDemons[i].Died -= OnPhaseOneEnemyDied;
            }
        }
    }
}
