using System;
using UnityEngine;

public static class GameProgression
{
    private const string CompletedLevelsKey = "HeroesSaveTheWorld.CompletedLevels";
    private const string AllLevelsUnlockedKey = "HeroesSaveTheWorld.AllLevelsUnlocked";
    private const string SelectedCharacterKey = "HeroesSaveTheWorld.SelectedCharacter";
    private const string CurrentLevelKey = "HeroesSaveTheWorld.CurrentLevel";
    private const string HasSavedGameKey = "HeroesSaveTheWorld.HasSavedGame";
    private static string pendingLevelScene = string.Empty;
    public const int LevelCount = 3;
    public const string KnightCharacterId = "Knight";
    public const string WizardCharacterId = "Wizard";
    private const string LegacySoldierCharacterId = "Soldier";
    private const string LegacyKoboldCharacterId = "Kobold";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPendingLevelScene()
    {
        pendingLevelScene = string.Empty;
    }

    public static string SelectedCharacterId
    {
        get { return PlayerPrefs.GetString(SelectedCharacterKey, string.Empty); }
    }

    public static bool HasSelectedCharacter
    {
        get { return IsKnightSelected || IsWizardSelected; }
    }

    public static bool IsKnightSelected
    {
        get
        {
            return SelectedCharacterId == KnightCharacterId ||
                SelectedCharacterId == LegacySoldierCharacterId;
        }
    }

    public static bool IsWizardSelected
    {
        get
        {
            return SelectedCharacterId == WizardCharacterId ||
                SelectedCharacterId == LegacyKoboldCharacterId;
        }
    }

    public static int CompletedLevels
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(CompletedLevelsKey, 0), 0, LevelCount); }
    }

    public static bool HasSavedGame
    {
        get
        {
            return PlayerPrefs.GetInt(HasSavedGameKey, 0) == 1 ||
                CompletedLevels > 0 ||
                HasSelectedCharacter;
        }
    }

    public static int CurrentLevel
    {
        get
        {
            int defaultLevel = Mathf.Min(CompletedLevels + 1, LevelCount);
            return Mathf.Clamp(PlayerPrefs.GetInt(CurrentLevelKey, defaultLevel), 1, LevelCount);
        }
    }

    public static int HighestUnlockedLevel
    {
        get
        {
            return PlayerPrefs.GetInt(AllLevelsUnlockedKey, 0) == 1
                ? LevelCount
                : Mathf.Min(CompletedLevels + 1, LevelCount);
        }
    }

    public static bool IsLevelUnlocked(int level)
    {
        return level >= 1 && level <= HighestUnlockedLevel;
    }

    public static void StartNewGame()
    {
        PlayerPrefs.DeleteKey(CompletedLevelsKey);
        PlayerPrefs.DeleteKey(AllLevelsUnlockedKey);
        PlayerPrefs.DeleteKey(SelectedCharacterKey);
        PlayerPrefs.SetInt(CurrentLevelKey, 1);
        PlayerPrefs.SetInt(HasSavedGameKey, 1);
        PlayerPrefs.Save();
    }

    public static void SaveCurrentLevel(int level)
    {
        if (level < 1 || level > LevelCount)
        {
            throw new ArgumentOutOfRangeException("level", "El nivel debe estar entre 1 y 3.");
        }

        PlayerPrefs.SetInt(CurrentLevelKey, level);
        PlayerPrefs.SetInt(HasSavedGameKey, 1);
        PlayerPrefs.Save();
    }

    public static void RequestLevelEntry(string sceneName)
    {
        pendingLevelScene = sceneName;
    }

    public static bool ConsumeLevelEntryRequest(string sceneName)
    {
        bool requested = pendingLevelScene == sceneName;
        pendingLevelScene = string.Empty;
        return requested;
    }

    public static void CompleteLevel(int level)
    {
        if (level < 1 || level > LevelCount)
        {
            throw new ArgumentOutOfRangeException("level", "El nivel debe estar entre 1 y 3.");
        }

        if (level > CompletedLevels)
        {
            PlayerPrefs.SetInt(CompletedLevelsKey, level);
        }

        SaveCurrentLevel(Mathf.Min(level + 1, LevelCount));
    }

    public static void UnlockAllLevels()
    {
        PlayerPrefs.SetInt(AllLevelsUnlockedKey, 1);
        PlayerPrefs.Save();
    }

    public static void SelectKnight()
    {
        PlayerPrefs.SetString(SelectedCharacterKey, KnightCharacterId);
        PlayerPrefs.Save();
    }

    public static void SelectWizard()
    {
        PlayerPrefs.SetString(SelectedCharacterKey, WizardCharacterId);
        PlayerPrefs.Save();
    }
}
