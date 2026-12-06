
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.Events;

public class PauseSettingsTransition : MonoBehaviour
{
    [Header("Video Player")]
    [SerializeField] private VideoPlayer videoPlayerPause;

    [Header("Videos")]
    [SerializeField] private VideoClip videoPause;
    [SerializeField] private VideoClip videoSettingsEntrada;

    [Header("Velocidade das Transicoes")]
    [Range(0.1f, 2f)]
    [SerializeField] private float velocidade = 1f;

    [Header("Botoes do Menu Pause")]
    [SerializeField] private GameObject botaoResume;
    [SerializeField] private GameObject botaoSettings;
    [SerializeField] private GameObject botaoRetry;
    [SerializeField] private GameObject botaoMainMenu;

    [Header("Botao Back e Painel do Settings")]
    [SerializeField] private GameObject botaoBackSettings;
    [SerializeField] private GameObject painelSettings;

    [Header("Ao terminar de voltar")]
    [SerializeField] private UnityEvent aoFinalizarVolta;

    private enum Estado
    {
        Pause,
        AbrindoSettings,
        SettingsAberto
    }

    private Estado estado = Estado.Pause;

    private float velocidadePause = 1f;

    private void Awake()
    {
        if (painelSettings == null)
        {
            SettingsUI ui = FindFirstObjectByType<SettingsUI>(FindObjectsInactive.Include);
            if (ui != null) painelSettings = ui.gameObject;
        }

        MostrarBotaoBack(false);
        MostrarPainelSettings(false);

        if (videoPlayerPause == null)
        {
            Debug.LogError(
                "[PauseSettings] VideoPlayer nao configurado!"
            );
            return;
        }

        velocidadePause = videoPlayerPause.playbackSpeed;

        if (videoPause == null)
        {
            Debug.LogWarning(
                "[PauseSettings] Configure o video original do Pause!"
            );
        }

        videoPlayerPause.loopPointReached += VideoTerminou;
    }

    private void OnEnable()
    {
        if (estado == Estado.Pause)
        {
            MostrarBotaoBack(false);
            MostrarPainelSettings(false);
        }
    }

    private void OnDisable()
    {
        // Se o menu de pause for fechado (ex: apertou ESC durante a abertura do Settings),
        // reseta o estado para não ativar o botão Back depois ao reabrir.
        if (estado != Estado.Pause)
        {
            estado = Estado.Pause;
            MostrarBotaoBack(false);
            MostrarPainelSettings(false);
            MostrarBotoesPause(true);
            if (videoPlayerPause != null && videoPlayerPause.isActiveAndEnabled && videoPause != null)
            {
                videoPlayerPause.Stop();
                videoPlayerPause.clip = videoPause;
                videoPlayerPause.isLooping = true;
                videoPlayerPause.playbackSpeed = velocidadePause;
            }
        }
    }

    private void OnDestroy()
    {
        if (videoPlayerPause != null)
        {
            videoPlayerPause.loopPointReached -= VideoTerminou;
            videoPlayerPause.Stop();
            videoPlayerPause.clip = null;
        }
    }

    private bool PrepararVideoPlayer()
    {
        if (videoPlayerPause == null)
        {
            Debug.LogError(
                "[PauseSettings] VideoPlayer nao configurado!"
            );
            return false;
        }

        if (!videoPlayerPause.gameObject.activeSelf)
            videoPlayerPause.gameObject.SetActive(true);

        if (!videoPlayerPause.enabled)
            videoPlayerPause.enabled = true;

        if (!videoPlayerPause.isActiveAndEnabled)
        {
            Debug.LogError(
                "[PauseSettings] VideoPlayer inativo. " +
                "Verifique os objetos pais na Hierarchy."
            );
            return false;
        }

        return true;
    }

    public void AbrirSettings()
    {
        if (estado != Estado.Pause)
            return;

        if (videoSettingsEntrada == null)
        {
            Debug.LogWarning(
                "[PauseSettings] Video de entrada nao configurado!"
            );
            return;
        }

        if (!TocarVideo(videoSettingsEntrada, false, velocidade))
            return;

        estado = Estado.AbrindoSettings;

        MostrarBotoesPause(false);
        MostrarBotaoBack(false);
        MostrarPainelSettings(false);
    }

    private void Update()
    {
        if (videoPlayerPause == null || estado != Estado.AbrindoSettings)
            return;

        if (videoSettingsEntrada == null || videoPlayerPause.clip != videoSettingsEntrada)
            return;

        bool chegouAoFim = false;

        // Verifica o ultimo frame.
        if (videoPlayerPause.frameCount > 0 &&
            videoPlayerPause.frame >= (long)videoPlayerPause.frameCount - 1)
        {
            chegouAoFim = true;
        }

        // Verificacao adicional pelo tempo do video.
        if (videoSettingsEntrada.length > 0 &&
            videoPlayerPause.time >= videoSettingsEntrada.length - 0.03)
        {
            chegouAoFim = true;
        }

        if (chegouAoFim)
        {
            CongelarSettings();
        }
    }

    private void CongelarSettings()
    {
        if (estado != Estado.AbrindoSettings)
            return;

        estado = Estado.SettingsAberto;

        if (videoPlayerPause != null &&
            videoPlayerPause.isActiveAndEnabled)
        {
            videoPlayerPause.Pause();
        }

        MostrarBotaoBack(true);
        MostrarPainelSettings(true);
    }

    public void VoltarDoSettings()
    {
        if (estado == Estado.Pause)
            return;

        RestaurarPause();
    }

    private bool TocarVideo(
        VideoClip clip,
        bool repetir,
        float velocidadeReproducao)
    {
        if (clip == null || !PrepararVideoPlayer())
            return false;

        videoPlayerPause.Stop();

        videoPlayerPause.source = VideoSource.VideoClip;
        videoPlayerPause.clip = clip;
        videoPlayerPause.isLooping = repetir;
        videoPlayerPause.playbackSpeed = velocidadeReproducao;

        videoPlayerPause.Play();

        return true;
    }

    private void VideoTerminou(VideoPlayer vp)
    {
        if (estado == Estado.AbrindoSettings && vp.clip == videoSettingsEntrada)
        {
            CongelarSettings();
        }
    }

    private void RestaurarPause()
    {
        estado = Estado.Pause;

        MostrarBotaoBack(false);
        MostrarPainelSettings(false);

        // Fecha o painel de Settings e executa
        // as funcoes configuradas no Inspector.
        aoFinalizarVolta?.Invoke();

        // Restaura os botoes originais.
        MostrarBotoesPause(true);

        if (videoPause == null)
        {
            Debug.LogError(
                "[PauseSettings] O campo Video Pause esta vazio! " +
                "Arraste o video original do menu Pause no Inspector."
            );
            return;
        }

        // Restaura instantaneamente o video do Pause em loop.
        TocarVideo(videoPause, true, velocidadePause);
    }

    private void MostrarBotoesPause(bool mostrar)
    {
        if (botaoResume != null)
            botaoResume.SetActive(mostrar);

        if (botaoSettings != null)
            botaoSettings.SetActive(mostrar);

        if (botaoRetry != null)
            botaoRetry.SetActive(mostrar);

        if (botaoMainMenu != null)
            botaoMainMenu.SetActive(mostrar);
    }

    private void MostrarBotaoBack(bool mostrar)
    {
        if (botaoBackSettings != null)
            botaoBackSettings.SetActive(mostrar);
    }

    private void MostrarPainelSettings(bool mostrar)
    {
        if (painelSettings != null)
            painelSettings.SetActive(mostrar);
    }
}
