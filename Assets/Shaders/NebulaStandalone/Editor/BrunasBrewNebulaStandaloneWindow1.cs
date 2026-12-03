using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BrunasBrew.NebulaStandalone.Editor
{
    /// <summary>
    /// Instalador independente. Nao modifica o rig de iluminacao nem cria GameObjects.
    /// Opera apenas no RenderSettings.skybox/cameras e, opcionalmente, no Renderer selecionado.
    /// </summary>
    public sealed class BrunasBrewNebulaStandaloneWindow : EditorWindow
    {
        private const string Root = "Assets/BrunasBrew/NebulaStandalone";
        private const string TexturePath = Root + "/Textures/T_BB_Nebula_360.png";
        private const string SkyMaterialPath = Root + "/Materials/M_BB_NebulaSkybox.mat";
        private const string FloorMaterialPath = Root + "/Materials/M_BB_NebulaFloor.mat";

        // Pode ser arrastada manualmente ou encontrada em qualquer pasta de Assets.
        private Texture2D selectedTexture;
        private string locatedPath = string.Empty;

        private bool applySky = true;
        private Renderer targetFloor;
        private bool replaceAllFloorSlots = true;
        private float skyExposure = 1.0f;
        private float skyRotation = 0f;
        private float floorBrightness = 1.15f;
        private Vector4 uvCrop = new Vector4(0.02f, 0.11f, 0.96f, 0.78f);

        [MenuItem("Brunas Brew/Fundo Nebuloso Independente/Configurar")]
        public static void Open()
        {
            GetWindow<BrunasBrewNebulaStandaloneWindow>("Fundo Nebuloso");
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("BRUNA'S BREW | FUNDO NEBULOSO", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "INDEPENDENTE da iluminacao. Usa a mesma nebulosa panoramica v3. " +
                "Nao cria planos, nao modifica luzes ou materiais da loja e nao repete a textura.",
                MessageType.Info);

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("TEXTURA", EditorStyles.boldLabel);
            selectedTexture = (Texture2D)EditorGUILayout.ObjectField(
                "Textura da nebulosa", selectedTexture, typeof(Texture2D), false);
            if (GUILayout.Button("LOCALIZAR TEXTURA AUTOMATICAMENTE"))
            {
                Texture2D found = ResolveTexture(out string foundPath);
                if (found != null)
                {
                    selectedTexture = found;
                    locatedPath = foundPath;
                    Debug.Log("[Bruna's Brew] Textura encontrada: " + foundPath);
                }
                else
                {
                    EditorUtility.DisplayDialog("Fundo Nebuloso",
                        "Nao encontrei uma Texture2D chamada T_BB_Nebula_360 em Assets. " +
                        "Arraste a textura do painel Project para o campo 'Textura da nebulosa'. " +
                        "Se ela nao puder ser selecionada, confirme no Inspector que foi importada como Texture Type = Default.", "OK");
                }
            }
            if (selectedTexture != null)
            {
                locatedPath = AssetDatabase.GetAssetPath(selectedTexture);
                EditorGUILayout.HelpBox("Textura selecionada: " + locatedPath, MessageType.None);
            }
            EditorGUILayout.Space(5);
            applySky = EditorGUILayout.ToggleLeft("Aplicar fundo infinito (Skybox 360 graus)", applySky);
            using (new EditorGUI.DisabledScope(!applySky))
            {
                skyExposure = EditorGUILayout.Slider("Brilho do fundo", skyExposure, 0.25f, 2f);
                skyRotation = EditorGUILayout.Slider("Rotacao", skyRotation, 0f, 360f);
            }

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("CHAO EXISTENTE (OPCIONAL)", EditorStyles.boldLabel);
            targetFloor = (Renderer)EditorGUILayout.ObjectField("Renderer do chao", targetFloor, typeof(Renderer), true);
            replaceAllFloorSlots = EditorGUILayout.ToggleLeft("Substituir todos os materiais deste Renderer", replaceAllFloorSlots);
            floorBrightness = EditorGUILayout.Slider("Brilho do chao", floorBrightness, 0.3f, 2f);

            EditorGUILayout.HelpBox(
                "Para cobrir um chao REAL, arraste o Mesh Renderer do chao externo. " +
                "A nebulosa e projetada uma unica vez sobre a largura inteira do objeto. " +
                "Se voce so quer o fundo infinito, deixe Renderer do chao = None. " +
                "A grade marrom da Scene View e apenas um guia do Editor e nao tem Renderer.",
                MessageType.None);

            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                EditorGUILayout.Space(10);
                if (GUILayout.Button("APLICAR FUNDO NEBULOSO", GUILayout.Height(36)))
                    Apply();
                if (GUILayout.Button("Selecionar material do Skybox", GUILayout.Height(24)))
                {
                    Material m = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
                    if (m != null) { Selection.activeObject = m; EditorGUIUtility.PingObject(m); }
                }
            }
            if (EditorApplication.isPlaying)
                EditorGUILayout.HelpBox("Saia do Play Mode para aplicar as alteracoes.", MessageType.Warning);
        }

        private void Apply()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;
            if (!applySky && targetFloor == null)
            {
                EditorUtility.DisplayDialog("Fundo Nebuloso", "Ative o Skybox ou selecione um Renderer de chao.", "OK");
                return;
            }
            if (targetFloor != null && targetFloor.gameObject.scene != scene)
            {
                EditorUtility.DisplayDialog("Fundo Nebuloso", "O Renderer precisa estar na cena aberta.", "OK");
                return;
            }

            Texture2D tex = ResolveTexture(out string resolvedTexturePath);
            if (tex == null)
            {
                EditorUtility.DisplayDialog("Fundo Nebuloso",
                    "A textura nao foi encontrada automaticamente.\n\n" +
                    "Arraste T_BB_Nebula_360 para o campo 'Textura da nebulosa' na janela. " +
                    "A pasta Materials vazia e normal antes de aplicar.", "OK");
                return;
            }
            locatedPath = resolvedTexturePath;
            Debug.Log("[Bruna's Brew] Usando textura da nebulosa em: " + resolvedTexturePath);
            EnsureFolder(Root + "/Materials");
            SetPanoramaImport(tex);
            // Nao voltar a usar caminho fixo depois de SaveAndReimport().
            Texture2D reloadedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(resolvedTexturePath);
            if (reloadedTexture != null) tex = reloadedTexture;

            bool didSky = false;
            bool didFloor = false;
            if (applySky)
            {
                Shader skyShader = Shader.Find("Skybox/Panoramic");
                if (skyShader == null)
                {
                    EditorUtility.DisplayDialog("Fundo Nebuloso", "O shader nativo Skybox/Panoramic nao foi encontrado. " +
                        "Confirme se este projeto usa Unity URP ou Built-in.", "OK");
                    return;
                }

                Material sky = EnsureMaterial(SkyMaterialPath, skyShader);
                Undo.RecordObject(sky, "Configurar Skybox Nebuloso");
                if (sky.HasProperty("_MainTex")) sky.SetTexture("_MainTex", tex);
                if (sky.HasProperty("_Mapping")) sky.SetFloat("_Mapping", 1f); // Latitude / longitude.
                if (sky.HasProperty("_ImageType")) sky.SetFloat("_ImageType", 0f); // 360 graus.
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", skyExposure);
                if (sky.HasProperty("_Rotation")) sky.SetFloat("_Rotation", skyRotation);
                if (sky.HasProperty("_Tint")) sky.SetColor("_Tint", Color.white);
                EditorUtility.SetDirty(sky);

                // Apenas o fundo; preserva RenderSettings.ambientMode, cores ambiente e todas as luzes.
                RenderSettings.skybox = sky;
                // Evita alterar cameras de UI/Overlay: so ajusta a Camera.main.
                Camera main = Camera.main;
                if (main == null || main.gameObject.scene != scene || main.cameraType != CameraType.Game)
                {
                    Camera[] cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    foreach (Camera candidate in cameras)
                    {
                        if (candidate.gameObject.scene != scene || candidate.cameraType != CameraType.Game) continue;
                        if (candidate.name.IndexOf("main", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            main = candidate;
                            break;
                        }
                        if (main == null) main = candidate;
                    }
                }
                if (main != null)
                {
                    Undo.RecordObject(main, "Exibir Skybox Nebuloso");
                    main.clearFlags = CameraClearFlags.Skybox;
                    // Um componente Skybox na camera pode sobrepor o skybox global.
                    Skybox overrideSky = main.GetComponent<Skybox>();
                    if (overrideSky != null && overrideSky.enabled)
                    {
                        Undo.RecordObject(overrideSky, "Atualizar Skybox da Camera");
                        overrideSky.material = sky;
                    }
                    EditorUtility.SetDirty(main);
                }
                didSky = true;
            }

            if (targetFloor != null)
            {
                Shader floorShader = Shader.Find("BrunasBrew/Nebula/FloorNoTile");
                if (floorShader == null)
                {
                    EditorUtility.DisplayDialog("Fundo Nebuloso", "Shader do chao nao encontrado. " +
                        "Verifique se BB_NebulaFloor_NoTile.shader foi importado e compilou sem erros.", "OK");
                    return;
                }
                Material floor = EnsureMaterial(FloorMaterialPath, floorShader);
                Undo.RecordObject(floor, "Configurar material do chao nebuloso");
                floor.SetTexture("_NebulaTex", tex);
                floor.SetColor("_Tint", Color.white);
                floor.SetFloat("_Brightness", floorBrightness);
                Bounds b = targetFloor.bounds;
                floor.SetVector("_FloorCenter", new Vector4(b.center.x, b.center.z, 0f, 0f));
                floor.SetVector("_FloorSize", new Vector4(Mathf.Max(0.05f, b.size.x), Mathf.Max(0.05f, b.size.z), 0f, 0f));
                floor.SetVector("_Crop", uvCrop);
                EditorUtility.SetDirty(floor);

                Undo.RecordObject(targetFloor, "Aplicar nebulosa no chao existente");
                Material[] materials = targetFloor.sharedMaterials;
                if (materials.Length == 0) materials = new Material[1];
                if (replaceAllFloorSlots)
                {
                    for (int i = 0; i < materials.Length; i++) materials[i] = floor;
                }
                else materials[0] = floor;
                targetFloor.sharedMaterials = materials;
                targetFloor.shadowCastingMode = ShadowCastingMode.Off;
                targetFloor.receiveShadows = false;
                EditorUtility.SetDirty(targetFloor);
                didFloor = true;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            SceneView.RepaintAll();
            Debug.Log("[Bruna's Brew] Nebulosa independente aplicada. Skybox=" + didSky + ", chao=" + didFloor);
            EditorUtility.DisplayDialog("Bruna's Brew",
                "Fundo nebuloso aplicado!\n\nSkybox: " + (didSky ? "Sim" : "Nao") +
                "\nChao existente: " + (didFloor ? "Sim" : "Nao") +
                "\n\nConfira na aba GAME e salve a cena (Ctrl+S).\n" +
                "Nenhuma luz foi alterada nem foi criado GameObject.", "OK");
        }

        /// <summary>
        /// Nao pressupoe que o usuario extraiu a pasta no caminho exato do ZIP.
        /// Procura no AssetDatabase, respeitando tambem a selecao manual.
        /// </summary>
        private Texture2D ResolveTexture(out string assetPath)
        {
            assetPath = string.Empty;

            if (selectedTexture != null)
            {
                string selectedPath = AssetDatabase.GetAssetPath(selectedTexture);
                if (!string.IsNullOrEmpty(selectedPath))
                {
                    assetPath = selectedPath;
                    return selectedTexture;
                }
            }

            Texture2D exact = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (exact != null)
            {
                assetPath = TexturePath;
                return exact;
            }

            // O nome pode estar em Assets/Assets, numa pasta renomeada etc.
            // Filtra por nome exato para evitar usar outra textura por engano.
            string[] guids = AssetDatabase.FindAssets("T_BB_Nebula_360");
            foreach (string guid in guids)
            {
                string candidatePath = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.Equals(Path.GetFileNameWithoutExtension(candidatePath),
                        "T_BB_Nebula_360", StringComparison.OrdinalIgnoreCase))
                    continue;

                Texture2D candidate = AssetDatabase.LoadAssetAtPath<Texture2D>(candidatePath);
                if (candidate == null) continue;
                assetPath = candidatePath;
                return candidate;
            }

            return null;
        }

        private static Material EnsureMaterial(string path, Shader shader)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                Undo.RecordObject(mat, "Corrigir Shader Nebuloso");
                mat.shader = shader;
            }
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void SetPanoramaImport(Texture2D tex)
        {
            string path = AssetDatabase.GetAssetPath(tex);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            bool changed = false;
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; changed = true; }
            if (importer.maxTextureSize < 4096) { importer.maxTextureSize = 4096; changed = true; }
            if (changed) importer.SaveAndReimport();
        }
    }
}
