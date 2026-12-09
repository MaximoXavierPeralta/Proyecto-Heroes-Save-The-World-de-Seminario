using UnityEngine;
using UnityEngine.SceneManagement;

public static class CombatSceneBootstrap
{
    private const string Level1SceneName = "SampleScene";
    private const string Level2SceneName = "Nivel2";
    private const string Level3SceneName = "Nivel3";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!scene.IsValid())
        {
            return;
        }

        string sceneName = scene.name;
        if (sceneName != Level1SceneName && sceneName != Level2SceneName && sceneName != Level3SceneName)
        {
            return;
        }

        if (sceneName == Level1SceneName && Object.FindFirstObjectByType<Level1ForestBackground2D>() == null)
        {
            GameObject bgRoot = new GameObject("Level 1 Forest Background");
            bgRoot.AddComponent<Level1ForestBackground2D>();
        }
        else if (sceneName == Level3SceneName && Object.FindFirstObjectByType<Level3ChamberBackground2D>() == null)
        {
            GameObject bgRoot = new GameObject("Level 3 Chamber Background");
            bgRoot.AddComponent<Level3ChamberBackground2D>();
        }

        GameProgression.ConsumeLevelEntryRequest(sceneName);

#if UNITY_EDITOR
        if (!GameProgression.HasSelectedCharacter)
        {
            GameProgression.SelectKnight();
        }
#endif

        if (!GameProgression.HasSelectedCharacter)
        {
            return;
        }

        PlayerController2D player = Object.FindFirstObjectByType<PlayerController2D>();
        if (player == null)
        {
            Debug.LogError("CombatSceneBootstrap no encontró PlayerController2D en la escena " + sceneName + ".");
            return;
        }

        if (!player.InitializeCharacterAnimations())
        {
            return;
        }

        player.gameObject.name = player.CharacterObjectName;

        CombatHealth2D playerHealth = player.GetComponent<CombatHealth2D>();
        if (playerHealth == null)
        {
            playerHealth = player.gameObject.AddComponent<CombatHealth2D>();
        }
        playerHealth.Configure(player.MaxHealth, true);

        BoxCollider2D levelBounds = FindLevelBoundsCollider();
        float floorHeight = levelBounds != null
            ? levelBounds.bounds.max.y
            : player.transform.position.y;

        CameraEdgeBounds2D cameraBounds = Object.FindFirstObjectByType<CameraEdgeBounds2D>();
        if (cameraBounds != null && levelBounds != null)
        {
            cameraBounds.ConfigureFollow(player.transform, levelBounds);
        }

        CombatHealth2D[] phaseOneHealths = InitializePhaseOneEnemies(
            sceneName,
            player.transform,
            playerHealth,
            floorHeight);

        CombatHealth2D bossHealth = InitializeBoss(
            player.transform,
            playerHealth,
            floorHeight,
            phaseOneHealths != null && phaseOneHealths.Length > 0);
        if (bossHealth == null)
        {
            Debug.LogError("CombatSceneBootstrap no encontró un jefe válido en la escena " + sceneName + ".");
            return;
        }

        CombatHud2D hud = Object.FindFirstObjectByType<CombatHud2D>();
        if (hud == null)
        {
            GameObject hudObject = new GameObject("Combat HUD");
            hud = hudObject.AddComponent<CombatHud2D>();
            hud.Initialize(playerHealth, bossHealth, phaseOneHealths);
        }

        if (phaseOneHealths != null && phaseOneHealths.Length > 0)
        {
            CthulhuBoss2D cthulhuBoss = Object.FindFirstObjectByType<CthulhuBoss2D>();
            if (cthulhuBoss != null && Object.FindFirstObjectByType<Level3Encounter2D>() == null)
            {
                GameObject encounterObj = new GameObject("Level 3 Encounter");
                Level3Encounter2D encounter = encounterObj.AddComponent<Level3Encounter2D>();
                encounter.Initialize(phaseOneHealths, cthulhuBoss, bossHealth, hud);
            }
        }
    }

    private static BoxCollider2D FindLevelBoundsCollider()
    {
        GameObject ground = GameObject.Find("Arena Ground Collision");
        if (ground != null)
        {
            BoxCollider2D groundCollider = ground.GetComponent<BoxCollider2D>();
            if (groundCollider != null)
            {
                return groundCollider;
            }
        }

        return null;
    }

    private static CombatHealth2D[] InitializePhaseOneEnemies(
        string sceneName,
        Transform playerTransform,
        CombatHealth2D playerHealth,
        float floorHeight)
    {
        if (sceneName != Level3SceneName)
        {
            return null;
        }

        FlyingDemonEnemy2D[] demons = Object.FindObjectsByType<FlyingDemonEnemy2D>(FindObjectsSortMode.None);
        if (demons == null || demons.Length == 0)
        {
            return null;
        }

        System.Array.Sort(demons, (a, b) => string.CompareOrdinal(a.gameObject.name, b.gameObject.name));
        CombatHealth2D[] demonHealths = new CombatHealth2D[demons.Length];
        for (int i = 0; i < demons.Length; i++)
        {
            CombatHealth2D demonHealth = EnsureHealth(demons[i].gameObject, 120);
            demons[i].Initialize(playerTransform, playerHealth, floorHeight, i * 0.85f);
            demonHealths[i] = demonHealth;
        }

        return demonHealths;
    }

    private static CombatHealth2D InitializeBoss(
        Transform playerTransform,
        CombatHealth2D playerHealth,
        float floorHeight,
        bool waitForPhaseTwo)
    {
        DemonSlimeBoss2D demonBoss = Object.FindFirstObjectByType<DemonSlimeBoss2D>();
        if (demonBoss != null)
        {
            CombatHealth2D bossHealth = EnsureHealth(demonBoss.gameObject, 1000);
            demonBoss.Initialize(playerTransform, playerHealth, floorHeight);
            return bossHealth;
        }

        FrostGuardianBoss2D frostBoss = Object.FindFirstObjectByType<FrostGuardianBoss2D>();
        if (frostBoss != null)
        {
            CombatHealth2D bossHealth = EnsureHealth(frostBoss.gameObject, 1300);
            frostBoss.Initialize(playerTransform, playerHealth, floorHeight);
            return bossHealth;
        }

        CthulhuBoss2D cthulhuBoss = Object.FindFirstObjectByType<CthulhuBoss2D>();
        if (cthulhuBoss != null)
        {
            CombatHealth2D bossHealth = EnsureHealth(cthulhuBoss.gameObject, 1700);
            cthulhuBoss.Initialize(playerTransform, playerHealth, floorHeight, waitForPhaseTwo);
            return bossHealth;
        }

        return null;
    }

    private static CombatHealth2D EnsureHealth(GameObject target, int fallbackMaxHealth)
    {
        CombatHealth2D health = target.GetComponent<CombatHealth2D>();
        if (health == null)
        {
            health = target.AddComponent<CombatHealth2D>();
            health.Configure(fallbackMaxHealth, false);
        }
        else
        {
            health.Configure(health.MaxHealth, false);
        }

        return health;
    }
}
