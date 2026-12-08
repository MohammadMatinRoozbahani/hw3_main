using UnityEngine;

public class Boss : MonoBehaviour
{
    enum Phase { Entry, Barrage, Aim, Dive, Return, RageEntry, Rage }

    [SerializeField] Rigidbody2D rb;
    [SerializeField] SpriteRenderer skin;
    [SerializeField] Material white;
    [SerializeField] int maxHp = 100;
    [SerializeField] int points = 2000;
    [SerializeField] float speed = 1.8f;
    [SerializeField] float eggSpeed = 4;
    [SerializeField] int eggCount = 3;
    [SerializeField] float volleyDelay = 1.6f;
    [SerializeField] float volleySpread = 12;
    [SerializeField] int summonCount = 2;
    [SerializeField] WaveDataSO helpers;

    const float top = 1.22f;
    Stage stage;
    Phase phase;
    Material normal;
    Vector2 aim;
    float timer;
    float t;
    float flashUntil;
    float nextFlash;
    int shots;
    int hp;

    public bool Alive => hp > 0;
    public int Hp => hp;
    public int MaxHp => maxHp;
    public Vector2 Pos => rb.position;
    public string Title { get; private set; }
    public string Attack
    {
        get
        {
            switch (phase)
            {
                case Phase.Entry: return "INCOMING";
                case Phase.Barrage: return "EGG STORM";
                case Phase.Aim: return "DIVE WARNING";
                case Phase.Dive: return "FEATHER DIVE";
                case Phase.Return: return "RECOVERING";
                default: return "ENRAGED";
            }
        }
    }

    public bool Angry => phase == Phase.RageEntry || phase == Phase.Rage;

    public void Setup(Stage owner, string title)
    {
        stage = owner;
        Title = title;
        normal = skin.sharedMaterial;
        hp = maxHp;
    }

    void FixedUpdate()
    {
        if (!Alive || !stage.Live)
            return;

        float dt = Time.fixedDeltaTime;
        timer -= dt;
        if (flashUntil > 0 && Time.time >= flashUntil)
        {
            skin.sharedMaterial = normal;
            flashUntil = 0;
        }

        switch (phase)
        {
            case Phase.Entry:
                Enter(dt);
                break;
            case Phase.Barrage:
                Barrage(dt);
                break;
            case Phase.Aim:
                Warn();
                break;
            case Phase.Dive:
                Dive(dt);
                break;
            case Phase.Return:
                Return(dt);
                break;
            case Phase.RageEntry:
                EnterRage(dt);
                break;
            case Phase.Rage:
                Rage(dt);
                break;
        }
    }

    void Enter(float dt)
    {
        Vector2 pos = Vector2.MoveTowards(rb.position, new Vector2(0, top), speed * 2.7f * dt);
        rb.MovePosition(pos);
        if (pos.y <= top + 0.01f)
        {
            if (hp * 10 < maxHp * 3)
                BeginRage();
            else
                Set(Phase.Barrage, 0.6f);
        }
    }

    void Sway(float dt, float pace)
    {
        t += dt * speed * pace;
        float x = Mathf.Sin(t) * 2.48f;
        float y = top + Mathf.Sin(t * 0.72f) * 0.18f;
        Vector2 goal = new Vector2(x, y);
        rb.MovePosition(Vector2.MoveTowards(rb.position, goal, speed * 2.5f * dt));
    }

    void Barrage(float dt)
    {
        Sway(dt, 0.59f);
        if (timer > 0)
            return;

        if (shots == 2)
        {
            aim = stage.ShipPos;
            aim.x = Mathf.Clamp(aim.x, -2.95f, 2.95f);
            aim.y = Mathf.Clamp(aim.y, -3.48f, -1.9f);
            Set(Phase.Aim, 0.82f);
            stage.FX.Warn(aim);
            return;
        }

        Eggs(shots == 0 ? -8f : 8f, eggCount, eggSpeed);
        shots++;
        timer = shots == 1 ? volleyDelay : 0.48f;
    }

    void Warn()
    {
        rb.MovePosition(rb.position);
        if (timer <= 0)
            Set(Phase.Dive, 0);
    }

    void Dive(float dt)
    {
        Vector2 pos = Vector2.MoveTowards(rb.position, aim, (5.4f + speed) * dt);
        rb.MovePosition(pos);
        if (timer <= 0)
        {
            Vector2 origin = pos + Vector2.down * 0.6f;
            stage.Feather(origin, new Vector2(-0.72f, -0.69f), eggSpeed + 1);
            stage.Feather(origin, new Vector2(0.72f, -0.69f), eggSpeed + 1);
            timer = 0.25f;
        }

        if ((pos - aim).sqrMagnitude < 0.001f)
        {
            stage.FX.Feathers(pos);
            Set(Phase.Return, 0);
        }
    }

    void Return(float dt)
    {
        Vector2 pos = Vector2.MoveTowards(rb.position, new Vector2(0, top), (4.8f + speed) * dt);
        rb.MovePosition(pos);
        if (pos.y >= top - 0.01f)
        {
            t = 0;
            Set(Phase.Barrage, 0.82f);
        }
    }

    void BeginRage()
    {
        Set(Phase.RageEntry, 0);
        stage.FX.Rage(rb.position);
    }

    void EnterRage(float dt)
    {
        Vector2 goal = new Vector2(rb.position.x, top);
        Vector2 pos = Vector2.MoveTowards(rb.position, goal, 7.5f * dt);
        rb.MovePosition(pos);
        if (pos.y != top)
            return;

        stage.Helpers(helpers, summonCount);
        Set(Phase.Rage, 0.55f);
    }

    void Rage(float dt)
    {
        Sway(dt, 0.84f);
        if (timer > 0)
            return;

        Vector2 dir = stage.ShipPos - rb.position;
        dir.y = Mathf.Min(dir.y, -1.8f);
        float angle = Mathf.Clamp(Vector2.SignedAngle(Vector2.down, dir), -27, 27);
        Eggs(angle, eggCount, eggSpeed * 1.18f);
        if (shots % 2 == 0)
            stage.Feather(rb.position + Vector2.down * 0.7f, dir.normalized, eggSpeed + 2);

        shots++;
        timer = volleyDelay * 0.62f;
    }

    void Eggs(float angle, int count, float sp)
    {
        Vector2 pos = rb.position + Vector2.down * 0.7f;
        for (int i = 0; i < count; i++)
        {
            float a = angle + (i - (count - 1) * 0.5f) * volleySpread;
            stage.Egg(pos, a, sp);
        }

        stage.Sound.Cluck(false);
    }

    void Set(Phase next, float wait)
    {
        phase = next;
        timer = wait;
        shots = 0;
        stage.BossHit();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (Alive && stage.Live && other.TryGetComponent(out Ship ship))
            ship.Hit();
    }

    public void Missile()
    {
        Hit(Mathf.RoundToInt(maxHp * 0.18f));
    }

    public void Hit(int damage)
    {
        if (!Alive || !stage.Live)
            return;

        hp = Mathf.Max(0, hp - damage);
        if (hp == 0)
        {
            stage.BossGone(rb.position, points);
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        if (Time.time >= nextFlash)
        {
            nextFlash = Time.time + 0.24f;
            flashUntil = Time.time + 0.07f;
            skin.sharedMaterial = white;
        }

        if (phase != Phase.Entry && !Angry && hp * 10 < maxHp * 3)
            BeginRage();
        else
            stage.BossHit();
    }
}
