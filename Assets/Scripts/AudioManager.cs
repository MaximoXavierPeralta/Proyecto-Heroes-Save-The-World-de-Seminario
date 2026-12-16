using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Reproductor de audio persistente del juego. Crea una fuente para música,
/// otra para ambiente y otra para efectos de sonido, y ajusta la música de
/// fondo y el ambiente al cargar cada escena.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const string MenuSceneName = "Menu";
    private const string Level1SceneName = "SampleScene";
    private const string Level2SceneName = "Nivel2";
    private const string Level3SceneName = "Nivel3";

    private AudioSource musicSource;
    private AudioSource ambientSource;
    private AudioSource sfxSource;
    private AudioSource footstepSource;
    private AudioSource uiSource;
    private string currentMusicPath;
    private string currentAmbientPath;
    private bool audioPaused;

    public static AudioManager EnsureExists()
    {
        if (Instance != null)
        {
            return Instance;
        }

        GameObject managerObject = new GameObject("Audio Manager");
        return managerObject.AddComponent<AudioManager>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        EnsureExists();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        CreateSources();
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplySceneAudio(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void CreateSources()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;

        ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.loop = true;
        ambientSource.playOnAwake = false;
        ambientSource.spatialBlend = 0f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        footstepSource = gameObject.AddComponent<AudioSource>();
        footstepSource.loop = true;
        footstepSource.playOnAwake = false;
        footstepSource.spatialBlend = 0f;

        // La interfaz usa una fuente propia que nunca se pausa, para que los
        // botones de los menús sigan sonando aunque el audio del nivel esté pausado.
        uiSource = gameObject.AddComponent<AudioSource>();
        uiSource.loop = false;
        uiSource.playOnAwake = false;
        uiSource.spatialBlend = 0f;
    }

    public void PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || sfxSource == null)
        {
            return;
        }

        sfxSource.pitch = Mathf.Clamp(pitch, 0.2f, 3f);
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    /// <summary>
    /// Reproduce un sonido de interfaz. Usa una fuente que no se pausa, para que
    /// los botones de los menús sigan sonando aunque el audio del nivel esté pausado.
    /// </summary>
    public void PlayUiSfx(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || uiSource == null)
        {
            return;
        }

        uiSource.pitch = Mathf.Clamp(pitch, 0.2f, 3f);
        uiSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    /// <summary>
    /// Reproduce la secuencia de pasos en bucle mientras el personaje camina.
    /// Si ya está sonando el mismo clip no se reinicia.
    /// </summary>
    public void PlayFootsteps(AudioClip clip, float volume)
    {
        if (clip == null || footstepSource == null)
        {
            return;
        }

        if (footstepSource.isPlaying && footstepSource.clip == clip)
        {
            return;
        }

        footstepSource.clip = clip;
        footstepSource.volume = Mathf.Clamp01(volume);
        footstepSource.loop = true;
        footstepSource.Play();
    }

    /// <summary>
    /// Detiene los pasos (al saltar, atacar, detenerse o recibir daño).
    /// </summary>
    public void StopFootsteps()
    {
        if (footstepSource != null && footstepSource.isPlaying)
        {
            footstepSource.Stop();
        }
    }

    public void PlayMusic(AudioClip clip, string path, float volume)
    {
        if (clip == null || musicSource == null)
        {
            return;
        }

        if (currentMusicPath == path && musicSource.isPlaying)
        {
            return;
        }

        currentMusicPath = path;
        musicSource.clip = clip;
        musicSource.volume = Mathf.Clamp01(volume);
        musicSource.loop = true;
        musicSource.Play();
    }

    public void StopMusic()
    {
        currentMusicPath = null;
        if (musicSource != null)
        {
            musicSource.Stop();
        }
    }

    public void PlayAmbient(AudioClip clip, string path, float volume)
    {
        if (clip == null || ambientSource == null)
        {
            return;
        }

        if (currentAmbientPath == path && ambientSource.isPlaying)
        {
            return;
        }

        currentAmbientPath = path;
        ambientSource.clip = clip;
        ambientSource.volume = Mathf.Clamp01(volume);
        ambientSource.loop = true;
        ambientSource.Play();
    }

    public void StopAmbient()
    {
        currentAmbientPath = null;
        if (ambientSource != null)
        {
            ambientSource.Stop();
        }
    }

    /// <summary>
    /// Pausa toda la musica, el ambiente y los efectos de sonido en curso.
    /// </summary>
    public void PauseAll()
    {
        if (audioPaused)
        {
            return;
        }

        audioPaused = true;

        if (musicSource != null)
        {
            musicSource.Pause();
        }

        if (ambientSource != null)
        {
            ambientSource.Pause();
        }

        if (sfxSource != null)
        {
            sfxSource.Pause();
        }

        if (footstepSource != null)
        {
            footstepSource.Pause();
        }
    }

    /// <summary>
    /// Reanuda el audio que hubiera sido pausado con <see cref="PauseAll"/>.
    /// </summary>
    public void ResumeAll()
    {
        if (!audioPaused)
        {
            return;
        }

        audioPaused = false;

        if (musicSource != null)
        {
            musicSource.UnPause();
        }

        if (ambientSource != null)
        {
            ambientSource.UnPause();
        }

        if (sfxSource != null)
        {
            sfxSource.UnPause();
        }

        if (footstepSource != null)
        {
            footstepSource.UnPause();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySceneAudio(scene.name);
    }

    private void ApplySceneAudio(string sceneName)
    {
        // Una nueva escena siempre arranca con el audio en marcha.
        ResumeAll();
        StopMusic();
        StopAmbient();
        StopFootsteps();

        if (sceneName == MenuSceneName)
        {
            GameAudio.PlayMusic(GameAudio.MusicMenu);
            return;
        }

        if (sceneName == Level1SceneName || sceneName == Level2SceneName || sceneName == Level3SceneName)
        {
            string ambientPath = GameAudio.AmbientPathForScene(sceneName);
            if (!string.IsNullOrEmpty(ambientPath))
            {
                GameAudio.PlayAmbient(ambientPath);
            }
        }

        if (sceneName == Level3SceneName)
        {
            // Precarga el tema del jefe en la fase 2. Si se cargara recien al
            // morir los demonios, la carga del clip en pleno combate produce un
            // tiron; aqui se hace al entrar al nivel.
            GameAudio.LoadClip(GameAudio.MusicBossNivel3);
        }
    }
}
