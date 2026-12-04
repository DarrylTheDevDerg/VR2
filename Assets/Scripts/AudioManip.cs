using UnityEngine;

public class AudioManip : MonoBehaviour
{
    public void PlaySound(string clipName)
    {
        AudioManager.instance.GetComponent<AudioPool>().GetAudioClip(clipName);
    }
}
