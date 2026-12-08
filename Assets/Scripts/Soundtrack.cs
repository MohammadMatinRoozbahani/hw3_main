using UnityEngine;

[CreateAssetMenu(menuName = "Starberry Patrol/Soundtrack")]
public class Soundtrack : ScriptableObject
{
    [SerializeField] AudioClip[] tracks;

    const string key = "Soundtrack";

    public int Selection
    {
        get
        {
            string name = PlayerPrefs.GetString(key, "");
            if (name == "")
                return 0;

            for (int i = 0; i < tracks.Length; i++)
            {
                if (tracks[i] != null && tracks[i].name == name)
                    return i + 1;
            }

            return 0;
        }
    }

    public void Step(int step)
    {
        int count = tracks.Length + 1;
        int index = (Selection + step % count + count) % count;
        AudioClip clip = Resolve(index, null);
        PlayerPrefs.SetString(key, clip == null ? "" : clip.name);
        PlayerPrefs.Save();
    }

    public AudioClip Resolve(int index, AudioClip fallback)
    {
        if (index > 0 && index <= tracks.Length && tracks[index - 1] != null)
            return tracks[index - 1];

        return fallback;
    }
}
