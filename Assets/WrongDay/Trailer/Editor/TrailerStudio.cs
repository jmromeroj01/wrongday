using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Wrong Day > Trailer Studio
// Ventana del editor para ver las tomas del tráiler, grabarlas (una o todas) y abrir las carpetas.
// Las tomas se graban en Play: el director mueve la cámara, el protagonista y los coches solo.
public class TrailerStudio : EditorWindow
{
    Vector2 desplazamiento;
    string filtro = "";

    [MenuItem("Wrong Day/Trailer Studio")]
    static void Abrir()
    {
        GetWindow<TrailerStudio>("Trailer Studio");
    }

    void OnInspectorUpdate()
    {
        Repaint();
    }

    static TrailerDirector Director()
    {
        if (TrailerDirector.Instancia != null) return TrailerDirector.Instancia;
        GameObject g = new GameObject("Trailer Director");
        return g.AddComponent<TrailerDirector>();
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Tráiler oficial de Wrong Day", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Abrir carpeta de producción")) EditorUtility.RevealInFinder(TrailerDirector.Carpeta);
        if (GUILayout.Button("Abrir tráiler final"))
            EditorUtility.RevealInFinder(Path.Combine(TrailerDirector.Carpeta, "12_Trailer_Final"));
        EditorGUILayout.EndHorizontal();

        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Entra en Play con una partida en la ciudad para grabar. Mientras se graba, la partida no se guarda.", MessageType.Info);
            if (GUILayout.Button("Entrar en Play")) EditorApplication.isPlaying = true;
            return;
        }

        TrailerDirector director = Director();
        EditorGUILayout.HelpBox("Estado: " + director.Estado, director.Grabando ? MessageType.Warning : MessageType.None);
        GUI.enabled = !director.Grabando;
        if (GUILayout.Button("Grabar TODAS las tomas (" + director.tomas.Count + ")")) director.Grabar(new List<TrailerDirector.Toma>(director.tomas));
        GUI.enabled = true;
        filtro = EditorGUILayout.TextField("Filtrar", filtro);

        desplazamiento = EditorGUILayout.BeginScrollView(desplazamiento);
        foreach (TrailerDirector.Toma t in director.tomas)
        {
            if (filtro.Length > 0 && !t.nombre.ToLower().Contains(filtro.ToLower())) continue;
            string carpeta = Path.Combine(TrailerDirector.Carpeta, "04_Grabaciones_Originales", t.id + "_" + t.nombre);
            int fotogramas = Directory.Exists(carpeta) ? Directory.GetFiles(carpeta, "*.jpg").Length : 0;
            int esperados = Mathf.RoundToInt(t.segundos * 30);
            string estado = fotogramas == 0 ? "sin grabar" : (fotogramas >= esperados ? "grabada" : "incompleta " + fotogramas + "/" + esperados);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(t.id + "  " + t.nombre, GUILayout.Width(300));
            EditorGUILayout.LabelField(t.tipo + " · " + t.segundos + " s · " + t.hora.ToString("00.0") + " h", GUILayout.Width(190));
            EditorGUILayout.LabelField(estado, GUILayout.Width(120));
            GUI.enabled = !director.Grabando;
            if (GUILayout.Button(fotogramas > 0 ? "Regrabar" : "Grabar", GUILayout.Width(70)))
                director.Grabar(new List<TrailerDirector.Toma> { t });
            GUI.enabled = true;
            if (GUILayout.Button("Ver", GUILayout.Width(40)) && Directory.Exists(carpeta)) EditorUtility.RevealInFinder(carpeta);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }
}
