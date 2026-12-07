using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Adapta VideoPlayers com VideoClip para VideoSource.Url em WebGL usando StreamingAssets/Videos.
/// </summary>
public static class WebGLVideoHelper
{
    public static string GetStreamingUrl(string clipName)
    {
        string basePath = Application.streamingAssetsPath.TrimEnd('/');
        return $"{basePath}/Videos/{UnityEngine.Networking.UnityWebRequest.EscapeURL(clipName).Replace("+", "%20")}.mp4";
    }

    public static void PlayClip(VideoPlayer vp, VideoClip clip, bool isLooping, float playbackSpeed = 1f)
    {
        if (vp == null || clip == null) return;

        vp.Stop();
        SetClipInternal(vp, clip, isLooping, playbackSpeed);
        vp.Play();
    }

    public static void SetClipOnly(VideoPlayer vp, VideoClip clip, bool isLooping, float playbackSpeed = 1f)
    {
        if (vp == null || clip == null) return;

        vp.Stop();
        SetClipInternal(vp, clip, isLooping, playbackSpeed);
    }

    private static void SetClipInternal(VideoPlayer vp, VideoClip clip, bool isLooping, float playbackSpeed)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        vp.source = VideoSource.Url;
        vp.url = GetStreamingUrl(clip.name);
        vp.audioOutputMode = VideoAudioOutputMode.None;
#else
        vp.source = VideoSource.VideoClip;
        vp.clip = clip;
#endif
        vp.isLooping = isLooping;
        vp.playbackSpeed = playbackSpeed;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitWebGLVideoConversion()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        ConvertSceneVideoPlayers();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ConvertSceneVideoPlayers();
    }

    private static void ConvertSceneVideoPlayers()
    {
        VideoPlayer[] players = Object.FindObjectsByType<VideoPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (VideoPlayer vp in players)
        {
            if (vp == null) continue;
            if (vp.source == VideoSource.VideoClip && vp.clip != null)
            {
                bool shouldPlay = vp.playOnAwake && vp.isActiveAndEnabled;
                vp.source = VideoSource.Url;
                vp.url = GetStreamingUrl(vp.clip.name);
                vp.audioOutputMode = VideoAudioOutputMode.None;
                if (shouldPlay)
                {
                    vp.Play();
                }
            }
        }
    }
#endif
}
