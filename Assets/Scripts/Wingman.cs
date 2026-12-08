using UnityEngine;

public class Wingman : MonoBehaviour
{
    [SerializeField] Stage stage;
    [SerializeField] Ship ship;
    [SerializeField] Transform craft;
    [SerializeField] GameObject shield;
    [SerializeField] Pooled bolt;

    const float duration = 16f;
    float until;
    float nextShot;
    int side;

    public int Seconds => Mathf.CeilToInt(Mathf.Max(0, until - Time.time));

    public void Deploy()
    {
        until = Time.time + duration;
        if (craft.gameObject.activeSelf)
            return;

        Vector2 p = ship.Pos;
        side = p.x > 0 ? -1 : 1;
        float x = Mathf.Clamp(p.x + side * 1.7f, -4f, 4f);
        craft.position = new Vector3(x, -Frame.Height - 0.35f, 0);
        craft.gameObject.SetActive(true);
        nextShot = Time.time + 0.3f;
    }

    void LateUpdate()
    {
        bool playing = stage.Status == Stage.State.Playing || stage.Status == Stage.State.Ready;
        shield.SetActive(playing && GameManager.I.Shielded);
        if (!playing || Time.time >= until)
        {
            craft.gameObject.SetActive(false);
            return;
        }

        if (stage.Paused)
            return;

        Vector3 p = ship.transform.position;
        if (p.x > 3.15f)
            side = -1;
        else if (p.x < -3.15f)
            side = 1;

        p.x += side * 0.92f;
        p.y += 0.4f;
        craft.position = Vector3.MoveTowards(craft.position, p, 11f * Time.deltaTime);

        if (!stage.CanShoot || Time.time < nextShot || craft.position.y < -Frame.Height)
            return;

        Vector2 start = craft.position;
        start.y += 0.33f;
        if (!stage.AimWing(start, out Vector2 dir))
            return;

        nextShot = Time.time + 0.7f;
        stage.Spawn(bolt, start, dir * 16.5f, 2);
        stage.Sound.WingShot();
    }
}
