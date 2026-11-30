using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class VentanaAmbientacion : EditorWindow
{
    ComponerAmbientacion.Zona zona;
    float densidad = 1;
    bool previsualizar;
    ZonaAmbientada datos;
    readonly Plane[] planos = new Plane[6];

    [MenuItem("Herramientas/Ambientación del mapa")]
    static void Abrir() => GetWindow<VentanaAmbientacion>("Ambientación del mapa");

    void OnEnable() => EditorApplication.update += Dibujar;
    void OnDisable()
    {
        EditorApplication.update -= Dibujar;
        SceneView.RepaintAll();
    }

    void OnGUI()
    {
        if (Application.isPlaying || SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != AmbientacionMapa.Mapa)
        {
            EditorGUILayout.HelpBox("Abre MapaV1 en modo edición como única escena.", MessageType.Info);
            return;
        }
        EditorGUI.BeginChangeCheck();
        zona = (ComponerAmbientacion.Zona)EditorGUILayout.EnumPopup("Zona", zona);
        if (EditorGUI.EndChangeCheck()) { datos = null; SceneView.RepaintAll(); }
        densidad = EditorGUILayout.Slider("Densidad de las manchas", densidad, .25f, 2f);
        if (GUILayout.Button("Generar o actualizar zona"))
        {
            ComponerAmbientacion.Generar(zona, densidad);
            datos = null;
        }
        if (!datos) datos = AssetDatabase.LoadAssetAtPath<ZonaAmbientada>(ComponerAmbientacion.Ruta(zona));
        using (new EditorGUI.DisabledScope(!datos))
        {
            previsualizar = EditorGUILayout.Toggle("Previsualizar en Scene", previsualizar);
            if (datos) EditorGUILayout.LabelField("Ejemplares guardados", datos.ejemplares.ToString());
            if (GUILayout.Button("Retirar decoración de esta zona") &&
                EditorUtility.DisplayDialog("Retirar decoración", "Se retirará solo el archivo generado para "+zona+".", "Retirar", "Cancelar"))
            {
                AssetDatabase.MoveAssetToTrash(ComponerAmbientacion.Ruta(zona));
                datos = null;
                SceneView.RepaintAll();
            }
        }
    }

    void Dibujar()
    {
        if (!previsualizar || !datos || Application.isPlaying || SceneManager.GetActiveScene().path != AmbientacionMapa.Mapa) return;
        var vista = SceneView.lastActiveSceneView;
        if (!vista || !vista.camera) return;
        GeometryUtility.CalculateFrustumPlanes(vista.camera, planos);
        datos.Dibujar(vista.camera, planos);
        vista.Repaint();
    }
}
