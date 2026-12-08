using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuUI : MonoBehaviour
{
    [SerializeField] Button newGame;
    [SerializeField] Button continueGame;
    [SerializeField] Button stageSelect;
    [SerializeField] GameObject home;
    [SerializeField] GameObject stages;
    [SerializeField] Button[] stageButtons;
    [SerializeField] Text[] stageStatus;
    [SerializeField] Text checkpoint;
    [SerializeField] Slider music;
    [SerializeField] Slider effects;
    [SerializeField] Text musicValue;
    [SerializeField] Text effectsValue;
    [SerializeField] AudioSource menuMusic;
    [SerializeField] AudioSource menuEffects;
    [SerializeField] AudioClip musicClip;
    [SerializeField] AudioClip sample;
    [SerializeField] Soundtrack soundtrack;
    [SerializeField] Text trackName;

    bool dirty;
    bool playSample;
    float saveAt;

    void Start()
    {
        music.SetValueWithoutNotify(GameAudio.MusicVolume);
        effects.SetValueWithoutNotify(GameAudio.EffectsVolume);
        ShowVolume(musicValue, music.value);
        ShowVolume(effectsValue, effects.value);
        menuMusic.spatialBlend = 0;
        menuMusic.volume = music.value * 0.55f;
        PlayTrack();
        menuEffects.spatialBlend = 0;
        menuEffects.volume = effects.value;
        Refresh();
        EventSystem.current.SetSelectedGameObject(newGame.gameObject);
    }

    void Update()
    {
        if (!dirty || Time.unscaledTime < saveAt)
            return;

        SaveVolume();
        if (playSample && menuEffects.volume > 0)
            menuEffects.PlayOneShot(sample, 0.72f);

        playSample = false;
    }

    void OnDisable()
    {
        if (dirty)
            SaveVolume();
    }

    void SaveVolume()
    {
        PlayerPrefs.Save();
        dirty = false;
    }

    static void ShowVolume(Text label, float value)
    {
        label.text = $"{Mathf.RoundToInt(value * 100)}%";
    }

    void PlayTrack()
    {
        int index = soundtrack.Selection;
        AudioClip clip = soundtrack.Resolve(index, musicClip);
        trackName.text = index == 0 ? "Stage Themes" : clip.name;
        if (menuMusic.isPlaying && menuMusic.clip == clip)
            return;

        menuMusic.Stop();
        menuMusic.clip = clip;
        menuMusic.Play();
    }

    public void ChangeTrack(int step)
    {
        soundtrack.Step(step);
        PlayTrack();
    }

    void Refresh()
    {
        SaveGame save = GameManager.I.CheckSave();
        continueGame.interactable = save != null;
        if (save == null)
            checkpoint.text = "No checkpoint yet";
        else
            checkpoint.text = $"Saved: Level {save.level} / Round {save.round}";
    }

    public void NewGame()
    {
        GameManager.I.StartGame();
    }

    public void Continue()
    {
        if (!GameManager.I.ContinueGame())
            Refresh();
    }

    public void OpenStages()
    {
        int unlocked = GameManager.I.UnlockedLevel;
        for (int i = 0; i < stageButtons.Length; i++)
        {
            bool open = i < unlocked;
            stageButtons[i].interactable = open;
            stageStatus[i].text = open ? "Play" : "Locked";
        }

        home.SetActive(false);
        stages.SetActive(true);
        int last = Mathf.Min(unlocked, stageButtons.Length) - 1;
        GameObject focus = last >= 0 ? stageButtons[last].gameObject : null;
        EventSystem.current.SetSelectedGameObject(focus);
    }

    public void CloseStages()
    {
        stages.SetActive(false);
        home.SetActive(true);
        EventSystem.current.SetSelectedGameObject(stageSelect.gameObject);
    }

    public void ReplayStage(int level)
    {
        GameManager.I.Replay(level);
    }

    public void BossRush()
    {
        GameManager.I.StartBossRush();
    }

    public void Quit()
    {
        GameManager.I.Quit();
    }

    public void Music(float value)
    {
        GameAudio.SetMusic(value);
        menuMusic.volume = value * 0.55f;
        ShowVolume(musicValue, value);
        dirty = true;
        saveAt = Time.unscaledTime + 0.17f;
    }

    public void Effects(float value)
    {
        GameAudio.SetEffects(value);
        menuEffects.Stop();
        menuEffects.volume = value;
        ShowVolume(effectsValue, value);
        playSample = value > 0;
        dirty = true;
        saveAt = Time.unscaledTime + 0.17f;
    }
}
