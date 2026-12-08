using UnityEngine;
using UnityEngine.InputSystem;

public class Ship : MonoBehaviour
{
    [SerializeField] Stage stage;
    [SerializeField] Rigidbody2D rb;
    [SerializeField] Animation blink;
    [SerializeField] float speed = 6.4f;
    [SerializeField] float marginX = 0.46f;
    [SerializeField] float marginY = 0.52f;
    [SerializeField] float topMargin = 2.37f;
    [SerializeField] WeaponDataSO[] weapons;
    [SerializeField] Pooled star;

    const float dashWait = 5f;
    Vector2 move;
    Vector2 dashDir;
    bool fire;
    bool tap;
    float nextShot;
    float safeUntil;
    float dashUntil;
    float nextDash;
    float nextTrail;

    public Vector2 Pos => rb.position;
    public WeaponDataSO Weapon => weapons[GameManager.I.Power - 1];
    public bool Dashing => Time.time < dashUntil;
    public float DashCharge => Mathf.Clamp01(1 - (nextDash - Time.time) / dashWait);

    public void Move(InputAction.CallbackContext ctx)
    {
        move = ctx.ReadValue<Vector2>();
    }

    public void Fire(InputAction.CallbackContext ctx)
    {
        fire = ctx.ReadValueAsButton();
        if (ctx.performed && stage.CanShoot)
            tap = true;
    }

    public void Missile(InputAction.CallbackContext ctx)
    {
        if (ctx.performed && stage.CanShoot && GameManager.I.UseMissile())
            stage.LaunchMissile(Pos);
    }

    public void Star(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed || !stage.CanShoot || !GameManager.I.UseStar())
            return;

        Vector2 pos = Pos + Vector2.up * 0.43f;
        for (int i = -3; i <= 3; i++)
        {
            Vector2 dir = Quaternion.Euler(0, 0, i * 12) * Vector2.up;
            stage.Spawn(star, pos, dir * 15.5f, 3);
        }

        stage.Sound.Pickup(true);
        stage.FX.Pickup(pos, true);
    }

    public void Dash(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed || !stage.CanShoot || Time.time < nextDash)
            return;

        dashDir = move.normalized;
        if (dashDir == Vector2.zero)
            dashDir = rb.position.x < 0 ? Vector2.right : Vector2.left;

        dashUntil = Time.time + 0.19f;
        nextDash = Time.time + dashWait;
        stage.Sound.Dash();
    }

    public void Pause(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            stage.Pause();
    }

    public void Retry(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            stage.Retry();
    }

    void FixedUpdate()
    {
        if (!stage.Live)
            return;

        Vector2 dir = Vector2.ClampMagnitude(move, 1);
        float sp = speed;
        if (Dashing)
        {
            dir = dashDir;
            sp = 23.5f;
            if (Time.time >= nextTrail)
            {
                stage.FX.Trail(rb.position, dir);
                nextTrail = Time.time + 0.035f;
            }
        }

        Vector2 pos = rb.position + dir * (sp * Time.fixedDeltaTime);
        pos.x = Mathf.Clamp(pos.x, -Frame.Width + marginX, Frame.Width - marginX);
        pos.y = Mathf.Clamp(pos.y, -Frame.Height + marginY, Frame.Height - topMargin);
        rb.MovePosition(pos);
    }

    void Update()
    {
        if (!stage.CanShoot)
        {
            tap = false;
            return;
        }

        if ((!fire && !tap) || Time.time < nextShot)
            return;

        WeaponDataSO gun = Weapon;
        nextShot = Time.time + gun.delay;
        tap = false;
        stage.Sound.Shot(GameManager.I.Power);
        for (int i = 0; i < gun.barrels.Length; i++)
        {
            Vector2 dir = Quaternion.Euler(0, 0, gun.angles[i]) * Vector2.up;
            stage.Spawn(gun.bullet, Pos + gun.barrels[i], dir * gun.speed, gun.damage);
        }
    }

    public void Hit()
    {
        if (!stage.Live || Time.time < safeUntil || Dashing)
            return;

        if (GameManager.I.UseShield())
        {
            safeUntil = Time.time + 0.55f;
            stage.Drops.ShieldHit(Pos);
            return;
        }

        safeUntil = Time.time + 1.44f;
        GameManager.I.Hit();
        stage.FX.Impact(Pos);

        if (GameManager.I.Lives <= 0)
        {
            rb.simulated = false;
            blink.gameObject.SetActive(false);
            stage.Lose();
            return;
        }

        stage.Sound.Hit();
        blink.Stop();
        blink.Play();
    }
}
