using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [SerializeField] Stage stage;
    [SerializeField] Text round;
    [SerializeField] Text theme;
    [SerializeField] Text score;
    [SerializeField] Text missiles;
    [SerializeField] Text power;
    [SerializeField] Image weapon;
    [SerializeField] Image[] lives;
    [SerializeField] Text star;
    [SerializeField] Text food;
    [SerializeField] Image foodBar;
    [SerializeField] Text dash;
    [SerializeField] Image dashBar;
    [SerializeField] Text bonusStatus;
    [SerializeField] GameObject notice;
    [SerializeField] Text noticeText;
    [SerializeField] Button pauseButton;
    [SerializeField] GameObject target;
    [SerializeField] Text targetText;
    [SerializeField] Text attack;
    [SerializeField] Image bossBar;
    [SerializeField] GameObject banner;
    [SerializeField] Text bannerText;
    [SerializeField] GameObject pause;
    [SerializeField] GameObject loss;
    [SerializeField] GameObject victory;
    [SerializeField] Button resume;
    [SerializeField] Button retry;
    [SerializeField] Button finish;
    [SerializeField] Text lossScore;
    [SerializeField] Text winTitle;
    [SerializeField] Text winScore;

    GameManager game;
    GameObject open;
    int lastWing = -1;
    bool lastShield;

    void OnEnable()
    {
        game = GameManager.I;
        game.Changed += Stats;
        stage.Changed += ShowStage;
    }

    void OnDisable()
    {
        if (game != null)
            game.Changed -= Stats;
        stage.Changed -= ShowStage;
    }

    void Update()
    {
        float charge = stage.DashCharge;
        dashBar.fillAmount = charge;
        dash.text = charge >= 1 ? "DASH  SHIFT" : "DASH";

        Drops drops = stage.Drops;
        int wing = drops.WingSeconds;
        bool shield = game.Shielded;
        if (wing != lastWing || shield != lastShield)
        {
            lastWing = wing;
            lastShield = shield;
            string status = wing > 0 ? $"WING  {wing}s" : "";
            if (shield)
                status += wing > 0 ? "\nSHIELD" : "SHIELD";

            bonusStatus.text = status;
        }

        bool show = stage.Live && Time.time < drops.NoticeUntil;
        if (notice.activeSelf != show)
            notice.SetActive(show);
        if (show)
            noticeText.text = drops.Notice;
    }

    void ShowStage()
    {
        LevelDataSO data = stage.Level;
        theme.text = game.BossRush ? "Boss Rush" : data.theme;
        if (game.BossRush)
            round.text = $"Boss {data.index}/{game.LevelCount}";
        else
            round.text = $"L{data.index}  R{stage.Round}/{data.waves.Length}";

        banner.SetActive(!string.IsNullOrEmpty(stage.Message));
        bannerText.text = stage.Message;

        Boss boss = stage.Target;
        theme.gameObject.SetActive(boss == null);
        target.SetActive(boss != null);
        if (boss != null)
        {
            targetText.text = $"{boss.Title}   {boss.Hp}/{boss.MaxHp}";
            attack.text = boss.Attack;
            bossBar.fillAmount = (float)boss.Hp / boss.MaxHp;
            bossBar.color = boss.Angry ? new Color32(246, 77, 108, 255) :
                                         new Color32(197, 83, 163, 255);
        }

        ShowPanel();
        Stats();
    }

    void ShowPanel()
    {
        GameObject panel = null;
        Button selected = null;
        if (stage.Paused)
        {
            panel = pause;
            selected = resume;
        }
        else if (stage.Status == Stage.State.Lost)
        {
            panel = loss;
            selected = retry;
            string label = game.BossRush ? "Boss" : "Level";
            lossScore.text = $"{label} {stage.Level.index}  /  Score {game.Score:D6}";
        }
        else if (stage.Status == Stage.State.Victory)
        {
            panel = victory;
            selected = finish;
            if (game.BossRush)
                winTitle.text = "Boss Rush cleared!";
            else
                winTitle.text = game.Replaying ? "Stage Complete" : "Galaxy saved!";
            winScore.text = $"Final score   {game.Score:D6}";
        }

        pauseButton.interactable = panel == null && stage.Live;
        if (open == panel)
            return;

        if (open != null)
            open.SetActive(false);

        open = panel;
        if (open != null)
            open.SetActive(true);

        GameObject focus = selected == null ? null : selected.gameObject;
        EventSystem.current.SetSelectedGameObject(focus);
    }

    void Stats()
    {
        score.text = game.Score.ToString("D6");
        missiles.text = game.Ammo.ToString();
        power.text = game.Power.ToString();
        weapon.sprite = stage.Weapon.icon;
        for (int i = 0; i < lives.Length; i++)
            lives[i].color = i < game.Lives ? Color.white : new Color(0.8f, 0.68f, 0.77f, 0.35f);

        food.text = $"FOOD  {game.Food}/{GameManager.FoodGoal}";
        foodBar.fillAmount = (float)game.Food / GameManager.FoodGoal;

        if (game.Eggs == GameManager.EggGoal)
        {
            star.text = "STAR  [C]";
            star.color = new Color32(255, 212, 125, 255);
        }
        else
        {
            star.text = $"STAR  {game.Eggs}/{GameManager.EggGoal}";
            star.color = new Color32(233, 209, 250, 255);
        }
    }
}
