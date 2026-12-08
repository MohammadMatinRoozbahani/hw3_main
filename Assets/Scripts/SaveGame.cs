using System;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveGame
{
    public int version;
    public int level;
    public int round;
    public int score;
    public int lives;
    public int missiles;
    public int power;
    public int food;
    public int eggs;
    public bool shield;

    static string PathName => Path.Combine(Application.persistentDataPath, "savegame.json");

    public static SaveGame Fresh(int level)
    {
        return new SaveGame
        {
            version = 1,
            level = level,
            round = 1,
            lives = GameManager.MaxLives,
            missiles = GameManager.StartMissiles,
            power = 1
        };
    }

    public static SaveGame Read()
    {
        try
        {
            if (File.Exists(PathName))
                return JsonUtility.FromJson<SaveGame>(File.ReadAllText(PathName));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                                  e is ArgumentException)
        {
            return null;
        }

        return null;
    }

    public void Write()
    {
        string path = PathName;
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(temp, JsonUtility.ToJson(this, true));
            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
            {
                try
                {
                    File.Move(temp, path);
                }
                catch (IOException) when (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
            }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning("Could not save the game. " + e.Message);
            Remove(temp);
        }
    }

    public static void Clear()
    {
        Remove(PathName);
    }

    static void Remove(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning("Could not remove a save file. " + e.Message);
        }
    }
}
