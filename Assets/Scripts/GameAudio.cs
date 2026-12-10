using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Punto de acceso estático al audio del juego. Carga los clips desde
/// Assets/Resources/Audio y los reproduce a través de <see cref="AudioManager"/>.
/// </summary>
public static class GameAudio
{
    // Música.
    public const string MusicMenu = "Audio/Music/menu_music";
    public const string MusicBossNivel1 = "Audio/Music/boss_nivel1";
    public const string MusicBossNivel2 = "Audio/Music/boss_nivel2";
    public const string MusicBossNivel3 = "Audio/Music/boss_nivel3";

    // Ambiente por nivel.
    public const string AmbientNivel1 = "Audio/Ambient/ambient_nivel1";
    public const string AmbientNivel3 = "Audio/Ambient/ambient_nivel3";

    // Pasos por nivel.
    public const string FootstepsNivel1 = "Audio/Footsteps/footsteps_nivel1";
    public const string FootstepsNivel2 = "Audio/Footsteps/footsteps_nivel2";
    public const string FootstepsNivel3 = "Audio/Footsteps/footsteps_nivel3";

    // Interfaz.
    public const string UiHover = "Audio/UI/ui_hover";
    public const string UiClick = "Audio/UI/ui_click";

    // Personaje.
    public const string Jump = "Audio/SFX/jump";
    public const string PlayerHurt = "Audio/SFX/player_hurt";
    public const string SwordSwing = "Audio/SFX/sword_swing";
    public const string SwordImpact = "Audio/SFX/sword_impact";
    public const string WizardAttack1 = "Audio/SFX/wizard_attack1";
    public const string WizardAttack2 = "Audio/SFX/wizard_attack2";

    // Enemigos y jefes.
    public const string DemonAttack = "Audio/SFX/demon_attack";
    public const string DemonDeath = "Audio/SFX/demon_death";
    public const string Boss1Attack = "Audio/SFX/boss1_attack";
    public const string Boss1Damage = "Audio/SFX/boss1_damage";
    public const string Boss1Death = "Audio/SFX/boss1_death";
    public const string Boss2Attack = "Audio/SFX/boss2_attack";
    public const string Boss2Damage = "Audio/SFX/boss2_damage";
    public const string Boss2Death = "Audio/SFX/boss2_death";
    public const string Boss3Attack = "Audio/SFX/boss3_attack";
    public const string Boss3Walk = "Audio/SFX/boss3_walk";
    public const string Boss3Death = "Audio/SFX/boss3_death";

    private const string Level1SceneName = "SampleScene";
    private const string Level2SceneName = "Nivel2";
    private const string Level3SceneName = "Nivel3";

    private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        Cache.Clear();
    }

    public static AudioClip LoadClip(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        AudioClip clip;
        if (Cache.TryGetValue(path, out clip))
        {
            return clip;
        }

        clip = Resources.Load<AudioClip>(path);
        if (clip == null)
        {
            Debug.LogError("No se pudo cargar el audio: Resources/" + path);
        }

        Cache[path] = clip;
        return clip;
    }

    public static void PlaySfx(string path, float volume = 1f, float pitch = 1f)
    {
        AudioClip clip = LoadClip(path);
        if (clip == null)
        {
            return;
        }

        AudioManager.EnsureExists().PlaySfx(clip, volume, pitch);
    }

    /// <summary>
    /// Sonido de interfaz (botones de menú). Se reproduce aunque el audio del
    /// nivel esté pausado por un menú.
    /// </summary>
    public static void PlayUiSfx(string path, float volume = 1f, float pitch = 1f)
    {
        AudioClip clip = LoadClip(path);
        if (clip == null)
        {
            return;
        }

        AudioManager.EnsureExists().PlayUiSfx(clip, volume, pitch);
    }

    public static void PlayMusic(string path, float volume = 0.55f)
    {
        AudioClip clip = LoadClip(path);
        if (clip == null)
        {
            return;
        }

        AudioManager.EnsureExists().PlayMusic(clip, path, volume);
    }

    public static void PlayAmbient(string path, float volume = 0.45f)
    {
        AudioClip clip = LoadClip(path);
        if (clip == null)
        {
            return;
        }

        AudioManager.EnsureExists().PlayAmbient(clip, path, volume);
    }

    public static void StopMusic()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopMusic();
        }
    }

    public static void StopAmbient()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopAmbient();
        }
    }

    public static void PlayFootsteps(string path, float volume = 0.45f)
    {
        AudioClip clip = LoadClip(path);
        if (clip == null)
        {
            return;
        }

        AudioManager.EnsureExists().PlayFootsteps(clip, volume);
    }

    public static void StopFootsteps()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopFootsteps();
        }
    }

    public static void PauseAll()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PauseAll();
        }
    }

    public static void ResumeAll()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ResumeAll();
        }
    }

    public static string FootstepPathForScene(string sceneName)
    {
        switch (sceneName)
        {
            case Level2SceneName:
                return FootstepsNivel2;
            case Level3SceneName:
                return FootstepsNivel3;
            default:
                return FootstepsNivel1;
        }
    }

    public static string AmbientPathForScene(string sceneName)
    {
        switch (sceneName)
        {
            case Level3SceneName:
                return AmbientNivel3;
            case Level1SceneName:
                return AmbientNivel1;
            default:
                return null;
        }
    }
}
