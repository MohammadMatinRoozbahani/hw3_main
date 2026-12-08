using UnityEngine;

public class GameAudio : MonoBehaviour
{
    [SerializeField] AudioSource music;
    [SerializeField] AudioSource effects;
    [SerializeField] Soundtrack soundtrack;
    [SerializeField] AudioClip laser;
    [SerializeField] AudioClip launch;
    [SerializeField] AudioClip explosion;
    [SerializeField] AudioClip cluck;
    [SerializeField] AudioClip drop;
    [SerializeField] AudioClip pickup;
    [SerializeField] AudioClip reward;
    [SerializeField] AudioClip hit;
    [SerializeField] AudioClip dash;

    const string musicKey = "MusicVolume";
    const string effectsKey = "EffectsVolume";
    float nextCluck;

    public static float MusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(musicKey, 0.55f));
    public static float EffectsVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(effectsKey, 0.75f));

    public static void SetMusic(float value)
    {
        PlayerPrefs.SetFloat(musicKey, Mathf.Clamp01(value));
    }

    public static void SetEffects(float value)
    {
        PlayerPrefs.SetFloat(effectsKey, Mathf.Clamp01(value));
    }

    public void PlayMusic(AudioClip clip)
    {
        clip = soundtrack.Resolve(soundtrack.Selection, clip);
        music.clip = clip;
        music.spatialBlend = 0;
        effects.spatialBlend = 0;
        music.volume = MusicVolume;
        effects.volume = EffectsVolume;
        if (clip != null)
            music.Play();
    }

    public void Pause(bool pause)
    {
        if (pause)
        {
            music.Pause();
            effects.Stop();
        }
        else
            music.UnPause();
    }

    public void Shot(int power)
    {
        effects.PlayOneShot(laser, 0.35f + power * 0.045f);
    }

    public void WingShot()
    {
        effects.PlayOneShot(laser, 0.23f);
    }

    public void Cluck(bool killed)
    {
        if (Time.time < nextCluck)
            return;

        nextCluck = Time.time + 0.09f;
        if (killed)
            effects.PlayOneShot(drop, 0.52f);
        else
            effects.PlayOneShot(cluck, 0.55f);
    }

    public void Pickup(bool big)
    {
        effects.PlayOneShot(big ? reward : pickup, 0.68f);
    }

    public void Launch() => effects.PlayOneShot(launch, 0.65f);
    public void Explosion() => effects.PlayOneShot(explosion);
    public void Hit() => effects.PlayOneShot(hit, 0.72f);
    public void Dash() => effects.PlayOneShot(dash, 0.72f);
}
