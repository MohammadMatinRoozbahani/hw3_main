using UnityEngine;

public class Pooled : MonoBehaviour
{
    public enum Kind
    {
        Laser, Egg, Gift, Rock, Star, Missile, Burst, Food, Feather,
        Wingman, Shield, Repair, WingShot
    }

    [SerializeField] Kind kind;
    [SerializeField] Rigidbody2D rb;
    [SerializeField] float lifetime = 8;
    [SerializeField] Animation fx;

    Pool pool;
    Stage stage;
    float timer;
    int hp;

    public Kind Type => kind;
    public float Life => lifetime;
    public Pooled Source { get; private set; }

    public void Setup(Pool owner, Pooled source)
    {
        pool = owner;
        Source = source;
    }

    public void Launch(Stage owner, Vector2 pos, Vector2 velocity, int health)
    {
        stage = owner;
        hp = health;
        timer = lifetime;
        float angle = 0;
        if (kind == Kind.Laser || kind == Kind.Egg || kind == Kind.Star ||
            kind == Kind.Missile || kind == Kind.Feather || kind == Kind.WingShot)
            angle = Vector2.SignedAngle(Vector2.up, velocity);

        transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
        gameObject.SetActive(true);
        rb.position = pos;
        rb.rotation = angle;
        rb.linearVelocity = velocity;
        rb.angularVelocity = kind == Kind.Rock ? Random.Range(-90f, 90f) : 0;

        if (fx != null)
        {
            fx.Stop();
            fx.Play();
            fx.Sample();
        }
    }

    void Update()
    {
        timer -= Time.deltaTime;
        Vector2 pos = rb.position;
        if (timer <= 0 || Mathf.Abs(pos.x) > Frame.Width + 1.25f ||
            pos.y > Frame.Height + 1.3f || pos.y < -Frame.Height - 1)
        {
            pool.Return(this);
            if (kind == Kind.Missile)
                stage.Detonate(pos);
        }
    }

    public void Shatter(bool charge)
    {
        stage.FX.Shell(rb.position);
        if (charge)
            GameManager.I.EggShot();
        pool.Return(this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!gameObject.activeSelf || !stage.Live)
            return;

        if (kind == Kind.Laser || kind == Kind.Star || kind == Kind.WingShot)
        {
            Shoot(other);
            return;
        }

        if (!other.TryGetComponent(out Ship ship))
            return;

        switch (kind)
        {
            case Kind.Food:
                stage.Drops.CollectFood(rb.position);
                break;
            case Kind.Gift:
                stage.Drops.CollectGift(rb.position);
                break;
            case Kind.Wingman:
            case Kind.Shield:
            case Kind.Repair:
                stage.Drops.CollectBonus(kind, rb.position);
                break;
            case Kind.Egg:
                bool dash = ship.Dashing;
                if (!dash)
                    ship.Hit();
                Shatter(dash);
                return;
            case Kind.Rock:
                ship.Hit();
                return;
            case Kind.Feather:
                ship.Hit();
                break;
            default:
                return;
        }

        pool.Return(this);
    }

    void Shoot(Collider2D other)
    {
        if (other.TryGetComponent(out Pooled item) && item.gameObject.activeSelf)
        {
            if (item.kind != Kind.Egg && item.kind != Kind.Rock && item.kind != Kind.Feather)
                return;

            item.hp -= hp;
            if (item.hp <= 0)
            {
                if (item.kind == Kind.Egg)
                    item.Shatter(kind == Kind.Laser);
                else
                {
                    if (item.kind == Kind.Rock)
                    {
                        GameManager.I.AddScore(60);
                        stage.FX.Rock(item.rb.position);
                    }

                    pool.Return(item);
                }
            }
        }
        else if (other.TryGetComponent(out Chicken chicken) && chicken.Alive)
            chicken.Hit(hp);
        else if (other.TryGetComponent(out Boss boss) && boss.Alive)
            boss.Hit(hp);
        else
            return;

        pool.Return(this);
    }
}
