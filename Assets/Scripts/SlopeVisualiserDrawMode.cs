using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CustomDrawMode
{
    private const string ModeName       = "Slope / Gradient";
    private const string ModeSection    = "Terrain Analysis";
    private const string ShaderName     = "Hidden/SlopeVisualiser";
    private const string BandsKey       = "SlopeVisualiser_Bands";
    private const string HideTerrainKey = "SlopeVisualiser_HideTerrain";

    private static Material  s_TerrainMaterial;
    private static readonly SceneView.CameraMode s_Mode;
    private static Shader s_Shader;
    private static Shader    s_TerrainShader;
    
    // Store original terrain materials so we can restore them
    private static readonly Dictionary<Terrain, Material> s_OriginalTerrainMaterials = new();
    
    private static int    s_Bands       = 8;
    private static bool   s_HideTerrain = false;
    
    private static readonly int Bands = Shader.PropertyToID("_Bands");

    static CustomDrawMode()
    {
        s_Bands       = EditorPrefs.GetInt(BandsKey, 8);
        s_HideTerrain = EditorPrefs.GetBool(HideTerrainKey, false);
        s_Mode        = SceneView.AddCameraMode(ModeName, ModeSection);

        SceneView.duringSceneGui += OnSceneGUI;
    }

    private static void OnSceneGUI(SceneView sceneView)
    {
        bool isActive = sceneView.cameraMode.drawMode == DrawCameraMode.UserDefined
                     && sceneView.cameraMode.name     == s_Mode.name;

        if (isActive)
        {
            EnsureShader(sceneView);
            DrawControls(sceneView);
        }
        else
        {
            if (s_Shader)
            {
                sceneView.SetSceneViewShaderReplace(null, null);
            }

            // sceneView.camera.ResetReplacementShader();
            RestoreTerrainMaterials();
        }
    }

    private static void EnsureShader(SceneView sceneView)
    {
        if (s_Shader == null)
        {
            s_Shader = Shader.Find(ShaderName);
        }

        if (s_Shader == null)
        {
            DrawWarning("Shader 'Hidden/SlopeVisualiser' not found.");
            return;
        }

        // When hiding terrain: only replace "Opaque" RenderType — terrain uses "Terrain" so it's skipped (not drawn)
        // When showing terrain: null replaces all RenderTypes
        // string tag = s_HideTerrain ? "Opaque" : string.Empty;
        // sceneView.SetSceneViewShaderReplace(s_Shader, tag);
        sceneView.SetSceneViewShaderReplace(s_Shader, "RenderType");
//        sceneView.camera.SetReplacementShader(s_Shader, "RenderType");
        Shader.SetGlobalFloat(Bands, s_Bands);

        if (s_HideTerrain)
        {
            RestoreTerrainMaterials();
        }
        else
        {
            ApplyTerrainMaterial();
        }
    }
    
    private static void ApplyTerrainMaterial()
    {
        if (!s_TerrainMaterial)
        {
            s_TerrainShader = Shader.Find(ShaderName);
            if (s_TerrainShader)
            {
                s_TerrainMaterial = new Material(s_TerrainShader);
                s_TerrainMaterial.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        if (!s_TerrainMaterial)
        {
            return;
        }

        // foreach (var terrain in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
        // {
        //     if (!s_OriginalTerrainMaterials.ContainsKey(terrain))
        //         s_OriginalTerrainMaterials[terrain] = terrain.materialTemplate;
        //
        //     terrain.materialTemplate = s_TerrainMaterial;
        //     terrain.Flush();
        // }
        foreach (Terrain terrain in Terrain.activeTerrains)
        {
            if (!s_OriginalTerrainMaterials.ContainsKey(terrain))
            {
                s_OriginalTerrainMaterials[terrain] = terrain.materialTemplate;
            }
            
            terrain.materialTemplate = s_TerrainMaterial;
            terrain.Flush();
        }

        // Terrain.activeTerrain.materialTemplate = s_TerrainMaterial;
        // Terrain.activeTerrain.Flush();
    }
    
    private static void RestoreTerrainMaterials()
    {
        foreach (KeyValuePair<Terrain, Material> kvp in s_OriginalTerrainMaterials)
        {
            if (kvp.Key)
            {
                kvp.Key.materialTemplate = kvp.Value;
                kvp.Key.Flush();
            }
        }

        s_OriginalTerrainMaterials.Clear();
    }

    private static void DrawControls(SceneView sceneView)
    {
        Handles.BeginGUI();

        Rect rect = new Rect(10, 10, 220, 155);
        GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);
        GUILayout.BeginArea(new Rect(rect.x + 8, rect.y + 8, rect.width - 16, rect.height - 16));

        GUILayout.Label("Slope Visualiser", EditorStyles.boldLabel);

        // Band count slider
        GUILayout.BeginHorizontal();
        GUILayout.Label("Bands", GUILayout.Width(50));
        int newBands = Mathf.RoundToInt(GUILayout.HorizontalSlider(s_Bands, 2, 255));
        GUILayout.Label(s_Bands.ToString(), GUILayout.Width(28));
        GUILayout.EndHorizontal();

        if (newBands != s_Bands)
        {
            s_Bands = newBands;
            EditorPrefs.SetInt(BandsKey, s_Bands);
            Shader.SetGlobalFloat(Bands, s_Bands);
            
            if (s_TerrainMaterial)
            {
                s_TerrainMaterial.SetFloat(Bands, s_Bands);
            }
            
            sceneView.Repaint();
        }

        // Hide terrain toggle
        GUILayout.Space(4);
        bool newHide = GUILayout.Toggle(s_HideTerrain, " Hide Terrain");
        if (newHide != s_HideTerrain)
        {
            s_HideTerrain = newHide;
            EditorPrefs.SetBool(HideTerrainKey, s_HideTerrain);
            sceneView.Repaint();
        }

        // Legend
        GUILayout.Space(6);
        GUILayout.Label("■ Blue  = flat (0°)",           ColorStyle(new Color(0.2f, 0.4f, 1f)));
        GUILayout.Label("■ Green = moderate slope",      ColorStyle(new Color(0.2f, 0.9f, 0.2f)));
        GUILayout.Label("■ Red   = steep / vertical",    ColorStyle(new Color(1f, 0.2f, 0.2f)));

        GUILayout.EndArea();
        Handles.EndGUI();
    }

    private static GUIStyle ColorStyle(Color c)
    {
        var s = new GUIStyle(EditorStyles.miniLabel);
        s.normal.textColor = c;
        return s;
    }

    private static void DrawWarning(string msg)
    {
        Handles.BeginGUI();
        GUILayout.BeginArea(new Rect(10, 10, 300, 40));
        EditorGUILayout.HelpBox(msg, MessageType.Warning);
        GUILayout.EndArea();
        Handles.EndGUI();
    }
}