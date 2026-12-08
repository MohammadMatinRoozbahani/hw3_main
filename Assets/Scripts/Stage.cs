using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Stage : MonoBehaviour
{
    public enum State { Ready, Playing, Lost, Cleared, Victory }

    [SerializeField] LevelDataSO level;
    [SerializeField] Ship ship;
    [SerializeField] Pool pool;
    [SerializeField] SpriteRenderer backdrop;
    [SerializeField] Pooled egg;
    [SerializeField] Pooled feather;
    [SerializeField] Pooled missile;
    [SerializeField] Pooled burst;
    [SerializeField] GameFX fx;
    [SerializeField] GameAudio sound;
    [SerializeField] Drops drops;

    readonly List<Chicken> chickens = new List<Chicken>();
    GameManager game;
    Coroutine run;

    public LevelDataSO Level => level;
    public int Round { get; private set; }
    public string Message { get; private set; }
    public Boss Target { get; private set; }
    public State Status { get; private set; }
    public bool Paused { get; private set; }
    public Vector2 ShipPos => ship.Pos;
    public WeaponDataSO Weapon => ship.Weapon;
    public float DashCharge => ship.DashCharge;
    public bool Live => !Paused && (Status == State.Ready || Status == State.Playing);
    public bool CanShoot => !Paused && Status == State.Playing;
    public GameFX FX => fx;
    public GameAudio Sound => sound;
    public Drops Drops => drops;
    public event Action Changed;

    void Start()
    {
        game = GameManager.I;
        game.Enter(level);
        backdrop.sprite = level.backdrop;
        sound.PlayMusic(level.music);
        run = StartCoroutine(RunStage());
    }

    IEnumerator RunStage()
    {
        if (game.BossRush)
            Round = 1;
        else
            yield return Rounds();

        string title = level.boss.gameObject.name;
        Set(State.Ready, title);
        yield return new WaitForSeconds(1);
        Vector2 pos = new Vector2(0, Frame.Height + 1.3f);
        Target = Instantiate(level.boss, pos, Quaternion.identity);
        Target.Setup(this, title);
        Set(State.Playing, "");

        while (Target != null)
            yield return null;

        if (Status == State.Cleared)
        {
            yield return new WaitForSeconds(1.6f);
            game.Next();
        }

        run = null;
    }

    IEnumerator Rounds()
    {
        for (int i = game.Round - 1; i < level.waves.Length; i++)
        {
            Round = i + 1;
            WaveDataSO wave = level.waves[i];
            drops.BeginWave(wave.bonus);
            string label = $"Round {Round}";
            if (wave.kind == WaveDataSO.Kind.Asteroids)
                label += " / Asteroid belt";

            game.Checkpoint(Round);
            Set(State.Ready, label);
            yield return new WaitForSeconds(0.85f);

            Set(State.Playing, "");
            if (wave.kind == WaveDataSO.Kind.Asteroids)
                yield return Rocks(wave);
            else
                yield return Flock(wave);

            if (Round < level.waves.Length)
                game.Checkpoint(Round + 1);

            while (pool.Has(Pooled.Kind.Missile))
                yield return null;

            pool.Clear(Pooled.Kind.Egg);
            Set(State.Ready, "");
            yield return new WaitForSeconds(0.65f);
        }
    }

    IEnumerator Flock(WaveDataSO wave)
    {
        for (int i = 0; i < wave.count; i++)
        {
            Vector2 pos = wave.slots[i % wave.slots.Length];
            AddChicken(wave, pos, i, false);
        }

        while (chickens.Count > 0)
            yield return null;
    }

    IEnumerator Rocks(WaveDataSO wave)
    {
        for (int i = 0; i < wave.count; i++)
        {
            Vector2 pos = wave.slots[i % wave.slots.Length];
            float x = UnityEngine.Random.Range(-0.72f, 0.72f);
            float speed = wave.speed * UnityEngine.Random.Range(0.87f, 1.13f);
            Spawn(wave.rock, pos, new Vector2(x, -speed), wave.rockHp);
            yield return new WaitForSeconds(wave.gap);
        }

        while (pool.Has(Pooled.Kind.Rock))
            yield return null;
    }

    void AddChicken(WaveDataSO wave, Vector2 pos, int i, bool small)
    {
        Chicken chicken = Instantiate(wave.chicken, transform);
        chickens.Add(chicken);
        chicken.Setup(this, wave, pos, i, small);
    }

    public void ChickenGone(Chicken chicken, Vector2 pos, bool reward, bool dropGift,
                            bool dropFood, int points)
    {
        chickens.Remove(chicken);
        if (dropFood)
            drops.ChickenDrop(pos, reward, dropGift, points);
    }

    public bool AimWing(Vector2 pos, out Vector2 dir)
    {
        dir = Vector2.zero;
        float distance = float.PositiveInfinity;
        if (Target != null && Target.Alive)
            CheckAim(pos, Target.Pos, ref dir, ref distance);

        foreach (Chicken chicken in chickens)
        {
            if (chicken.Alive)
                CheckAim(pos, chicken.Pos, ref dir, ref distance);
        }

        return distance < float.PositiveInfinity;
    }

    static void CheckAim(Vector2 from, Vector2 pos, ref Vector2 dir, ref float best)
    {
        Vector2 gap = pos - from;
        if (pos.y > Frame.Height || gap.y < 0.42f || Mathf.Abs(gap.x) > gap.y * 1.05f)
            return;

        float distance = gap.sqrMagnitude;
        if (distance < best)
        {
            best = distance;
            dir = gap.normalized;
        }
    }

    public void Spawn(Pooled prefab, Vector2 pos, Vector2 velocity, int hp = 1)
    {
        pool.Spawn(prefab, this, pos, velocity, hp);
    }

    public void Egg(Vector2 pos, float angle, float speed)
    {
        Vector2 dir = Quaternion.Euler(0, 0, angle) * Vector2.down;
        Spawn(egg, pos, dir * speed);
    }

    public void Feather(Vector2 pos, Vector2 dir, float speed)
    {
        Spawn(feather, pos, dir * speed);
    }

    public void LaunchMissile(Vector2 pos)
    {
        pos.y += 0.55f;
        float top = Mathf.Min(pos.y + 4.4f, Frame.Height - 0.65f);
        float speed = (top - pos.y) / missile.Life;
        Spawn(missile, pos, Vector2.up * speed);
        sound.Launch();
    }

    public void Detonate(Vector2 pos)
    {
        if (!Live)
            return;

        pos.y = Mathf.Min(pos.y, Frame.Height - 0.65f);
        Spawn(burst, pos, Vector2.zero);
        fx.Blast(pos);
        sound.Explosion();
        pool.Clear(Pooled.Kind.Egg, true);
        pool.Clear(Pooled.Kind.Feather);

        while (chickens.Count > 0)
            chickens[chickens.Count - 1].Kill(true);

        if (Target != null)
            Target.Missile();
    }

    public void Helpers(WaveDataSO wave, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float x = (i - (count - 1) * 0.5f) * 1.45f;
            AddChicken(wave, new Vector2(x, 0.55f), i, true);
        }
    }

    public void BossHit()
    {
        Changed?.Invoke();
    }

    public void BossGone(Vector2 pos, int points)
    {
        Target = null;
        pool.Clear(Pooled.Kind.Egg, true);
        pool.Clear(Pooled.Kind.Feather);
        pool.Clear(Pooled.Kind.Missile);
        pool.Clear(Pooled.Kind.Gift);
        pool.Clear(Pooled.Kind.Food);
        pool.Clear(Pooled.Kind.Wingman);
        pool.Clear(Pooled.Kind.Shield);
        pool.Clear(Pooled.Kind.Repair);
        pool.Clear(Pooled.Kind.Laser);
        pool.Clear(Pooled.Kind.Star);
        pool.Clear(Pooled.Kind.WingShot);

        while (chickens.Count > 0)
            chickens[chickens.Count - 1].Kill(false, false);

        Spawn(burst, pos, Vector2.zero);
        fx.Blast(pos);
        sound.Explosion();
        game.AddScore(points);

        bool more = game.HasNext;
        game.FinishLevel();
        if (more)
        {
            string label = game.BossRush ? "Boss defeated" : $"Level {level.index} cleared";
            Set(State.Cleared, label);
        }
        else
            Set(State.Victory, "");
    }

    void Set(State next, string message)
    {
        Status = next;
        Message = message;
        Changed?.Invoke();
    }

    public void Lose()
    {
        StopCoroutine(run);
        run = null;
        game.SaveLoss();
        Set(State.Lost, "");
        Time.timeScale = 0;
        sound.Pause(true);
        sound.Hit();
    }

    public void Retry()
    {
        if (Status == State.Lost)
            game.Retry();
    }

    public void Menu()
    {
        if (Paused || Status == State.Lost || Status == State.Victory)
            game.Menu();
    }

    public void Pause()
    {
        if (Status == State.Lost || Status == State.Victory)
        {
            Menu();
            return;
        }

        if (Status != State.Ready && Status != State.Playing)
            return;

        Paused = !Paused;
        Time.timeScale = Paused ? 0 : 1;
        sound.Pause(Paused);
        Changed?.Invoke();
    }
}
