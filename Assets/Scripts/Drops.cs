using UnityEngine;

public class Drops : MonoBehaviour
{
    [SerializeField] Stage stage;
    [SerializeField] Pooled gift;
    [SerializeField] Pooled food;
    [SerializeField] Wingman wingman;

    Pooled bonus;
    int kills;

    public int WingSeconds => wingman.Seconds;
    public string Notice { get; private set; }
    public float NoticeUntil { get; private set; }

    public void BeginWave(Pooled item)
    {
        bonus = item;
        kills = 0;
    }

    public void ChickenDrop(Vector2 pos, bool reward, bool dropGift, int points)
    {
        stage.FX.Feathers(pos);
        stage.Sound.Cluck(true);
        if (reward)
            GameManager.I.AddScore(points);

        Vector2 foodDir = Vector2.down * 2.45f;
        if (dropGift)
        {
            float side = pos.x < 0 ? 1 : -1;
            foodDir.x = side * 0.52f;
            stage.Spawn(gift, pos, new Vector2(-side * 0.38f, -1.7f));
        }

        stage.Spawn(food, pos, foodDir);

        if (!reward || bonus == null || stage.Target != null)
            return;

        kills++;
        if (kills < 2)
            return;

        float x = Mathf.Clamp(pos.x, -3.55f, 3.55f);
        float y = Mathf.Clamp(pos.y, -2.7f, 3.55f);
        float dir = x < 0 ? 1 : -1;
        stage.Spawn(bonus, new Vector2(x + dir * 0.48f, y), new Vector2(dir * 0.32f, -1.6f));
        bonus = null;
    }

    public void CollectFood(Vector2 pos)
    {
        bool reward = GameManager.I.CollectFood();
        stage.Sound.Pickup(reward);
        stage.FX.Pickup(pos, reward);
        if (reward)
            ShowNotice("+1 Missile");
    }

    public void CollectGift(Vector2 pos)
    {
        GameManager.I.Gift();
        stage.Sound.Pickup(true);
        stage.FX.Pickup(pos, true);
    }

    public void CollectBonus(Pooled.Kind kind, Vector2 pos)
    {
        GameManager game = GameManager.I;
        switch (kind)
        {
            case Pooled.Kind.Wingman:
                wingman.Deploy();
                ShowNotice("Wingman deployed");
                break;
            case Pooled.Kind.Shield:
                if (game.ArmShield())
                    ShowNotice("Shield armed");
                else
                {
                    game.AddScore(180);
                    ShowNotice("Shield bonus +180");
                }
                break;
            case Pooled.Kind.Repair:
                if (game.Repair())
                    ShowNotice("Repair +1 life");
                else
                {
                    game.AddScore(250);
                    ShowNotice("Repair bonus +250");
                }
                break;
        }

        stage.Sound.Pickup(true);
        stage.FX.Pickup(pos, true);
    }

    public void ShieldHit(Vector2 pos)
    {
        stage.FX.ShieldBreak(pos);
        stage.Sound.Pickup(false);
        ShowNotice("Shield blocked a hit");
    }

    void ShowNotice(string message)
    {
        Notice = message;
        NoticeUntil = Time.time + 1.8f;
    }
}
