using UnityEngine;

public class GameFX : MonoBehaviour
{
    [SerializeField] Stage stage;
    [SerializeField] Transform cam;
    [SerializeField] ParticleSystem sparks;
    [SerializeField] ParticleSystem plumes;
    [SerializeField] ParticleSystem shells;
    [SerializeField] ParticleSystem rings;
    [SerializeField] ParticleSystem ghosts;

    float shake;
    float strength;
    float exhaust;
    Vector3 cameraPos;

    void Awake()
    {
        cameraPos = cam.localPosition;
        Prepare(sparks);
        Prepare(plumes);
        Prepare(shells);
        Prepare(rings);
        Prepare(ghosts);

        var size = rings.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.34f, 1, 1));
    }

    void Prepare(ParticleSystem ps)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles = 210;

        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;

        var colors = ps.colorOverLifetime;
        colors.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.9f, 0.36f),
                    new GradientAlphaKey(0, 1) });
        colors.color = fade;
        ps.Play();
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0)
            return;

        if (shake > 0)
        {
            shake = Mathf.Max(0, shake - dt);
            Vector2 offset = Random.insideUnitCircle * (strength * shake / 0.28f);
            cam.localPosition = cameraPos + (Vector3)offset;
        }

        if (!stage.Live)
            return;

        exhaust -= dt;
        if (exhaust <= 0)
        {
            exhaust = 0.045f;
            Vector2 pos = stage.ShipPos + Vector2.down * 0.42f;
            Emit(sparks, pos, new Vector2(Random.Range(-0.45f, 0.45f), -2.35f),
                 0.25f, Random.Range(0.13f, 0.28f), new Color(1, 0.72f, 0.58f));
        }
    }

    void Emit(ParticleSystem ps, Vector2 pos, Vector2 velocity, float life, float size,
              Color color, float rotation = 0)
    {
        var item = new ParticleSystem.EmitParams
        {
            position = pos,
            velocity = velocity,
            startLifetime = life,
            startSize = size,
            startColor = color,
            rotation = rotation
        };
        ps.Emit(item, 1);
    }

    void Spray(ParticleSystem ps, Vector2 pos, int count, float speed, float size, Color tint)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 vel = Random.insideUnitCircle.normalized * Random.Range(speed * 0.4f, speed);
            Emit(ps, pos, vel, Random.Range(0.28f, 0.55f),
                 Random.Range(size * 0.65f, size), tint, Random.Range(0, 360f));
        }
    }

    public void Feathers(Vector2 pos)
    {
        Spray(plumes, pos, 8, 3.4f, 0.34f, new Color(1, 0.92f, 0.97f));
    }

    public void Shell(Vector2 pos)
    {
        Spray(shells, pos, 6, 2.2f, 0.27f, Color.white);
    }

    public void Rock(Vector2 pos)
    {
        Spray(shells, pos, 9, 3.5f, 0.3f, new Color(0.91f, 0.56f, 0.68f));
    }

    public void Warn(Vector2 pos)
    {
        Emit(rings, pos, Vector2.zero, 0.82f, 2.85f, new Color(1f, 0.42f, 0.58f));
    }

    public void Rage(Vector2 pos)
    {
        Emit(rings, pos, Vector2.zero, 0.62f, 4.1f, new Color(1, 0.74f, 0.48f));
        Feathers(pos);
    }

    public void ShieldBreak(Vector2 pos)
    {
        Color tint = new Color(0.56f, 0.91f, 1);
        Emit(rings, pos, Vector2.zero, 0.38f, 2.75f, tint);
        Spray(sparks, pos, 12, 4f, 0.3f, tint);
    }

    public void Blast(Vector2 pos)
    {
        Emit(rings, pos, Vector2.zero, 0.56f, 11.5f, new Color(1, 0.84f, 0.58f));
        Emit(rings, pos, Vector2.zero, 0.42f, 8f, new Color(1, 0.5f, 0.76f));
        Spray(sparks, pos, 36, 11f, 0.52f, new Color(1, 0.83f, 0.72f));
        shake = 0.28f;
        strength = 0.22f;
    }

    public void Impact(Vector2 pos)
    {
        Spray(sparks, pos, 11, 3.9f, 0.31f, Color.white);
        if (shake < 0.15f)
        {
            shake = 0.15f;
            strength = 0.15f;
        }
    }

    public void Pickup(Vector2 pos, bool big)
    {
        int count = big ? 15 : 7;
        Spray(sparks, pos, count, 3f, 0.3f, new Color(1, 0.9f, 0.65f));
        if (big)
            Emit(rings, pos, Vector2.zero, 0.31f, 2.1f, new Color(1, 0.88f, 0.51f));
    }

    public void Trail(Vector2 pos, Vector2 dir)
    {
        Color pink = new Color(1f, 0.69f, 0.93f, 0.74f);
        Emit(ghosts, pos, Vector2.zero, 0.31f, 1.1f, pink);
        Emit(sparks, pos, -dir * 2.2f, 0.39f, 0.53f, Color.white);
        Spray(sparks, pos, 3, 2.4f, 0.32f, new Color(0.68f, 0.78f, 1f));
    }
}
