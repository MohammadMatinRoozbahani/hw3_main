using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public class GameManager : MonoBehaviour
{
    enum RunMode { Campaign, Replay, BossRush }

    public const int EggGoal = 3;
    public const int FoodGoal = 12;
    public const int StartMissiles = 2;
    public const int MaxLives = 3;
    const string unlockKey = "UnlockedLevel";
    public static GameManager I { get; private set; }

    [SerializeField] LevelDataSO[] levels;

    SaveGame data;
    bool loading;
    RunMode mode;

    public int Level => data.level;
    public int LevelCount => levels.Length;
    public int Round => data.round;
    public int Lives => data.lives;
    public int Score => data.score;
    public int Ammo => data.missiles;
    public int Power => data.power;
    public int Food => data.food;
    public int Eggs => data.eggs;
    public bool Shielded => data.shield;
    public bool Replaying => mode == RunMode.Replay;
    public bool BossRush => mode == RunMode.BossRush;
    public bool HasNext => !Replaying && Level < levels.Length;
    public int UnlockedLevel => Mathf.Clamp(PlayerPrefs.GetInt(unlockKey, 1), 1, levels.Length);
    public event Action Changed;

    void Awake()
    {
        if (I != null && I != this)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        I = this;
        data = SaveGame.Fresh(0);
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += SceneReady;
        SaveGame save = CheckSave();
        if (save != null)
            Unlock(save.level);
    }

    void OnDestroy()
    {
        if (I == this)
        {
            SceneManager.sceneLoaded -= SceneReady;
            I = null;
        }
    }

    void SceneReady(Scene scene, LoadSceneMode mode)
    {
        loading = false;
    }

    public void StartGame()
    {
        if (loading)
            return;

        mode = RunMode.Campaign;
        data = SaveGame.Fresh(1);
        data.Write();
        Load(levels[0].scene);
    }

    public SaveGame CheckSave()
    {
        SaveGame save = SaveGame.Read();
        if (save == null || save.version != 1 || save.level < 1 || save.level > levels.Length)
            return null;

        if (save.round < 1 || save.round > levels[save.level - 1].waves.Length ||
            save.score < 0 || save.lives < 1 || save.lives > MaxLives || save.missiles < 0 ||
            save.power < 1 || save.power > 3 || save.food < 0 || save.food >= FoodGoal ||
            save.eggs < 0 || save.eggs > EggGoal)
            return null;

        return save;
    }

    public bool ContinueGame()
    {
        if (loading)
            return false;

        SaveGame save = CheckSave();
        if (save == null)
            return false;

        mode = RunMode.Campaign;
        Unlock(save.level);
        data = save;
        Load(levels[Level - 1].scene);
        return true;
    }

    public void Replay(int level)
    {
        if (loading || level < 1 || level > UnlockedLevel)
            return;

        mode = RunMode.Replay;
        data = SaveGame.Fresh(level);
        Load(levels[level - 1].scene);
    }

    public void StartBossRush()
    {
        if (loading)
            return;

        mode = RunMode.BossRush;
        data = SaveGame.Fresh(1);
        data.power = 3;
        Load(levels[0].scene);
    }

    void Unlock(int level)
    {
        if (level <= UnlockedLevel)
            return;

        PlayerPrefs.SetInt(unlockKey, level);
        PlayerPrefs.Save();
    }

    public void Enter(LevelDataSO level)
    {
        if (Level != level.index)
            data = SaveGame.Fresh(level.index);
    }

    public void Checkpoint(int round)
    {
        data.round = round;
        if (mode == RunMode.Campaign)
            data.Write();
    }

    public void FinishLevel()
    {
        if (!BossRush && Level < levels.Length)
            Unlock(Level + 1);

        if (Replaying)
            return;

        if (!HasNext)
        {
            if (mode == RunMode.Campaign)
                SaveGame.Clear();
            return;
        }

        data.level++;
        Checkpoint(1);
    }

    public void Next()
    {
        Load(levels[Level - 1].scene);
    }

    public void SaveLoss()
    {
        if (mode == RunMode.Campaign)
            SaveGame.Fresh(Level).Write();
    }

    public void Retry()
    {
        if (BossRush)
        {
            StartBossRush();
            return;
        }

        if (loading)
            return;

        data = SaveGame.Fresh(Level);
        Load(levels[Level - 1].scene);
    }

    public void Menu()
    {
        Load("MainMenu");
    }

    public void Quit()
    {
        Application.Quit();
    }

    void Load(string scene)
    {
        if (loading)
            return;

        loading = true;
        Time.timeScale = 1;
        SceneManager.LoadScene(scene);
    }

    public void AddScore(int points)
    {
        data.score += points;
        Changed?.Invoke();
    }

    public void Gift()
    {
        data.power = Mathf.Min(3, Power + 1);
        Changed?.Invoke();
    }

    public bool CollectFood()
    {
        data.score += 35;
        data.food++;

        bool bonus = Food >= FoodGoal;
        if (bonus)
        {
            data.food = 0;
            data.missiles++;
        }
        Changed?.Invoke();
        return bonus;
    }

    public bool ArmShield()
    {
        if (data.shield)
            return false;

        data.shield = true;
        Changed?.Invoke();
        return true;
    }

    public bool UseShield()
    {
        if (!data.shield)
            return false;

        data.shield = false;
        Changed?.Invoke();
        return true;
    }

    public bool Repair()
    {
        if (Lives >= MaxLives)
            return false;

        data.lives++;
        Changed?.Invoke();
        return true;
    }

    public void Hit()
    {
        data.lives = Mathf.Max(0, Lives - 1);
        data.power = Mathf.Max(1, Power - 1);
        Changed?.Invoke();
    }

    public bool UseMissile()
    {
        if (Ammo <= 0)
            return false;

        data.missiles--;
        Changed?.Invoke();
        return true;
    }

    public void EggShot()
    {
        if (Eggs >= EggGoal)
            return;

        data.eggs++;
        Changed?.Invoke();
    }

    public bool UseStar()
    {
        if (Eggs < EggGoal)
            return false;

        data.eggs = 0;
        Changed?.Invoke();
        return true;
    }
}
