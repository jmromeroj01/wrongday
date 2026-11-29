using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(NPCVisualCustomizer))]
public sealed class NPCVisualInspector : Editor
{
    public override void OnInspectorGUI()
    {
        var npc=(NPCVisualCustomizer)target;
        bool cambio=DrawDefaultInspector();
        bool generar=GUILayout.Button("Generar apariencia con la semilla");
        bool aleatorio=GUILayout.Button("Generar apariencia aleatoria");
        if (!cambio && !generar && !aleatorio) return;
        Undo.RegisterFullObjectHierarchyUndo(npc.gameObject,"Editar apariencia del NPC");
        if (aleatorio) npc.Generar(new System.Random().Next());
        else if (generar) npc.Generar();
        else npc.Aplicar();
        foreach (var t in npc.GetComponentsInChildren<Transform>(true))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
        }
        foreach (var r in npc.GetComponentsInChildren<Renderer>(true))
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        PrefabUtility.RecordPrefabInstancePropertyModifications(npc);
        EditorUtility.SetDirty(npc);
    }
}
