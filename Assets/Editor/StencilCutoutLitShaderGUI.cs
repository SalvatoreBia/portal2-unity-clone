using UnityEngine;
using UnityEditor;

public class StencilCutoutLitShaderGUI : ShaderGUI
{
    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        Material targetMat = materialEditor.target as Material;
        
        // Find properties
        MaterialProperty mainTex = FindProperty("_MainTex", properties);
        MaterialProperty color = FindProperty("_Color", properties);
        
        MaterialProperty tilingModeX = FindProperty("_TilingModeX", properties);
        MaterialProperty tilingModeY = FindProperty("_TilingModeY", properties);
        
        MaterialProperty dynamicTilingX = FindProperty("_DynamicTilingX", properties);
        MaterialProperty dynamicTilingY = FindProperty("_DynamicTilingY", properties);

        EditorGUI.BeginChangeCheck();

        // Color
        materialEditor.ShaderProperty(color, "Color");

        EditorGUILayout.Space();

        // Texture (Single Line)
        materialEditor.TexturePropertySingleLine(new GUIContent("Albedo (Base)"), mainTex);

        // --- Independent Axis Tiling UI ---
        
        EditorGUI.indentLevel++;

        // Helper to draw a row for an axis
        void DrawAxisRow(string label, MaterialProperty modeProp, MaterialProperty dynamicProp, bool isX)
        {
            EditorGUILayout.BeginHorizontal();
            
            // Label and Mode Dropdown
            int currentMode = (int)modeProp.floatValue; // 0=Static, 1=Dynamic
            
            // Calculate label width or use standard
            EditorGUIUtility.labelWidth = 80;
            currentMode = (int)(TilingMode)EditorGUILayout.EnumPopup(label + " Mode", (TilingMode)currentMode, GUILayout.Width(200));
            modeProp.floatValue = (float)currentMode;

            // Update Keywords based on mode
            string keyword = isX ? "_TILINGMODEX_DYNAMIC" : "_TILINGMODEY_DYNAMIC";
            if (currentMode == 1) targetMat.EnableKeyword(keyword);
            else targetMat.DisableKeyword(keyword);

            // Value Field
            // If Static: Show Tiling value from MainTex_ST (X or Y)
            // If Dynamic: Show Size value from DynamicProp
            
            // NOTE: Accessing MainTex_ST components individually via MaterialProperty is tricky in OnGUI 
            // because _MainTex is a texture property which implicitly has ST.
            // But we can modify textureScaleAndOffset directly on the material if needed, 
            // or we use separate float fields if we want to show them purely inline.
            // However, standard `materialEditor.TextureScaleOffsetProperty` works on the whole vec4. 
            // Making truly independent float fields for Tiling.x vs Tiling.y is cleaner visually here.
            
            EditorGUILayout.Space();
            
            // Draw Value Field
            // We need to read/write specific components
            Vector4 st = targetMat.GetVector("_MainTex_ST");
            float staticVal = isX ? st.x : st.y;
            float dynamicVal = dynamicProp.floatValue;

            EditorGUIUtility.labelWidth = 60;
            if (currentMode == 0) // Static
            {
                // Show "Tiling"
                float newVal = EditorGUILayout.FloatField("Tiling", staticVal);
                if (newVal != staticVal)
                {
                   if (isX) st.x = newVal; else st.y = newVal;
                   targetMat.SetVector("_MainTex_ST", st);
                }
            }
            else // Dynamic
            {
                 // Show "Size"
                 float newVal = EditorGUILayout.FloatField("Size(M)", dynamicVal);
                 dynamicProp.floatValue = newVal;
            }

            EditorGUILayout.EndHorizontal();
            
            // Optional: Offset for Static?
            // If Static, we might want to show Offset too.
            // To keep it compact, maybe we skip offset in this simplified view 
            // OR we add a second line if Static.
            // User asked for style consistency. The "Tiling Mode" row is the main thing.
            // Let's stick to Tiling Scale vs Size first. 
            // If user needs Offset, we can add it. But usually Tiling is the main factor.
            // Actually, let's allow Offset if Static.
            
            if (currentMode == 0)
            {
                float offsetVal = isX ? st.z : st.w;
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(84); // Indent to align with value
                EditorGUIUtility.labelWidth = 60;
                float newOffset = EditorGUILayout.FloatField("Offset", offsetVal);
                if (newOffset != offsetVal)
                {
                   if (isX) st.z = newOffset; else st.w = newOffset;
                   targetMat.SetVector("_MainTex_ST", st);
                }
                EditorGUILayout.EndHorizontal();
            }
        }
        
        DrawAxisRow("X", tilingModeX, dynamicTilingX, true);
        DrawAxisRow("Y", tilingModeY, dynamicTilingY, false);
        
        EditorGUI.indentLevel--;
    }
    
    public enum TilingMode
    {
        Static = 0,
        Dynamic = 1
    }
}
