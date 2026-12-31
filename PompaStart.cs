using UnityEngine;

// Dodaje model pompy do sceny po nacisnieciu Play.
public static class PompaStart
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Uruchom()
    {
        if (Object.FindFirstObjectByType<PompaPW7>() != null) return;
        var go = new GameObject("PompaPW7");
        go.transform.position = new Vector3(0, 1.1f, 1.2f);
        go.AddComponent<PompaPW7>();
    }
}
