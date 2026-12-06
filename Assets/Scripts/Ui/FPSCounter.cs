using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Contador leve de FPS exibido no canto superior esquerdo da tela.
/// Criado automaticamente ao iniciar o jogo; pressione F3 para mostrar/ocultar.
/// </summary>
public class FPSCounter : MonoBehaviour
{
    private const float IntervaloAtualizacao = 0.5f;

    private static FPSCounter instance;

    private bool visivel = false;
    private float tempoAcumulado;
    private int framesAcumulados;
    private string textoFPS = "FPS: --";

    private GUIStyle estiloTexto;
    private GUIStyle estiloFundo;
    private Rect areaFundo = new Rect(10f, 10f, 145f, 28f);
    private Rect areaTexto = new Rect(18f, 14f, 130f, 22f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Inicializar()
    {
        if (instance != null) return;

        GameObject go = new GameObject("FPSCounter");
        instance = go.AddComponent<FPSCounter>();
        DontDestroyOnLoad(go);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            visivel = !visivel;

        if (!visivel) return;

        tempoAcumulado += Time.unscaledDeltaTime;
        framesAcumulados++;

        if (tempoAcumulado >= IntervaloAtualizacao)
        {
            float fps = framesAcumulados / tempoAcumulado;
            float ms = (tempoAcumulado / framesAcumulados) * 1000f;
            textoFPS = $"FPS: {Mathf.RoundToInt(fps)} ({ms:0.0} ms)";

            tempoAcumulado = 0f;
            framesAcumulados = 0;
        }
    }

    private void OnGUI()
    {
        if (!visivel) return;

        if (estiloTexto == null)
        {
            estiloTexto = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
            estiloTexto.normal.textColor = Color.white;

            Texture2D texFundo = new Texture2D(1, 1);
            texFundo.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.55f));
            texFundo.Apply();

            estiloFundo = new GUIStyle(GUI.skin.box);
            estiloFundo.normal.background = texFundo;
        }

        GUI.Box(areaFundo, GUIContent.none, estiloFundo);
        GUI.Label(areaTexto, textoFPS, estiloTexto);
    }
}
