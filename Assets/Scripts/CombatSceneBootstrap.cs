using UnityEngine;
using UnityEngine.SceneManagement;

public static class CombatSceneBootstrap
{
    private const string Level1SceneName = "SampleScene";
    private const string Level2SceneName = "Nivel2";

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
        if (sceneName != Level1SceneName && sceneName != Level2SceneName)
        {
            return;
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

        CombatHealth2D bossHealth = InitializeBoss(player.transform, playerHealth, floorHeight);
        if (bossHealth == null)
        {
            Debug.LogError("CombatSceneBootstrap no encontró un jefe válido en la escena " + sceneName + ".");
            return;
        }

        if (Object.FindFirstObjectByType<CombatHud2D>() == null)
        {
            GameObject hudObject = new GameObject("Combat HUD");
            CombatHud2D hud = hudObject.AddComponent<CombatHud2D>();
            hud.Initialize(playerHealth, bossHealth);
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

    private static CombatHealth2D InitializeBoss(
        Transform playerTransform,
        CombatHealth2D playerHealth,
        float floorHeight)
    {
        DemonSlimeBoss2D demonBoss = Object.FindFirstObjectByType<DemonSlimeBoss2D>();
        if (demonBoss != null)
        {
            CombatHealth2D bossHealth = EnsureHealth(demonBoss.gameObject, 500);
            demonBoss.Initialize(playerTransform, playerHealth, floorHeight);
            return bossHealth;
        }

        FrostGuardianBoss2D frostBoss = Object.FindFirstObjectByType<FrostGuardianBoss2D>();
        if (frostBoss != null)
        {
            CombatHealth2D bossHealth = EnsureHealth(frostBoss.gameObject, 500);
            frostBoss.Initialize(playerTransform, playerHealth, floorHeight);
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
