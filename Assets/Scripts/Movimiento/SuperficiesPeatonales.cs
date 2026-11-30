using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

internal sealed class SuperficiesPeatonales
{
    readonly Dictionary<Mesh, Mesh> mallas = new();

    public void Recoger(Transform calles, List<NavMeshBuildSource> fuentes)
    {
        foreach (var filtro in calles.GetComponentsInChildren<MeshFilter>())
        {
            Mesh modelo = filtro.sharedMesh;
            if (modelo == null || !modelo.isReadable || !EsTramoPeatonal(filtro.name)) continue;
            if (!mallas.TryGetValue(modelo, out Mesh superficie))
            {
                superficie = Extraer(modelo, filtro.name.StartsWith("Road Sidewalk"));
                mallas.Add(modelo, superficie);
            }
            if (superficie != null)
                fuentes.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Mesh,
                    sourceObject = superficie,
                    transform = filtro.transform.localToWorldMatrix,
                    area = 0
                });
        }
    }

    static bool EsTramoPeatonal(string nombre) =>
        nombre.StartsWith("Road Lane") || nombre.StartsWith("Road Corner")
        || nombre.StartsWith("Road Intersection") || nombre.StartsWith("Road T_Intersection")
        || nombre.StartsWith("Road Sidewalk");

    static Mesh Extraer(Mesh modelo, bool aceraAislada)
    {
        var vertices = modelo.vertices;
        var indices = modelo.triangles;
        var puntos = new List<Vector3>();
        var caras = new List<int>();
        var franjas = new Dictionary<(bool, int), SortedSet<int>>();
        for (int i = 0; i < indices.Length; i += 3)
        {
            Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
            Vector3 min = Vector3.Min(a, Vector3.Min(b, c)), max = Vector3.Max(a, Vector3.Max(b, c));
            if (max.y - min.y > .015f) continue;
            float alturaAcera = aceraAislada ? modelo.bounds.max.y : .2f;
            if (Mathf.Abs(min.y - alturaAcera) < .035f)
            {
                Triangulo(puntos, caras, a, b, c);
                continue;
            }
            if (Mathf.Abs(min.y) > .035f) continue;
            Vector3 ancho = max - min, centro = (min + max) * .5f;
            if (EsFranja(ancho.x, ancho.z)) AgregarFranja(franjas, true, centro.x, centro.z);
            if (EsFranja(ancho.z, ancho.x)) AgregarFranja(franjas, false, centro.z, centro.x);
        }

        foreach (var grupo in franjas)
        {
            var (enX, eje) = grupo.Key;
            var marcas = grupo.Value;
            // Las líneas discontinuas del carril no forman una hilera de franjas contiguas.
            if (marcas.Count < 6 || marcas.Max - marcas.Min < 36 || marcas.Min > -15 || marcas.Max < 15) continue;
            float inicio = marcas.Min * .25f - 2.2f, fin = marcas.Max * .25f + 2.2f;
            float lado = eje * .25f;
            Vector3 Punto(float x, float z) => enX ? new Vector3(x, .025f, z) : new Vector3(z, .025f, x);
            Vector3 a = Punto(inicio, lado - 1.48f), b = Punto(inicio, lado + 1.48f);
            Vector3 c = Punto(fin, lado + 1.48f), d = Punto(fin, lado - 1.48f);
            Triangulo(puntos, caras, a, b, c);
            Triangulo(puntos, caras, a, c, d);
        }

        if (caras.Count == 0) return null;
        var superficie = new Mesh { name = modelo.name + " · aceras y cruces" };
        superficie.SetVertices(puntos);
        superficie.SetTriangles(caras, 0);
        return superficie;
    }

    static bool EsFranja(float corto, float largo) => corto > .55f && corto < 1f && largo > 2.7f && largo < 3.2f;

    static void AgregarFranja(Dictionary<(bool, int), SortedSet<int>> franjas, bool ejeX, float corto, float largo)
    {
        var clave = (ejeX, Mathf.RoundToInt(largo * 4f));
        if (!franjas.TryGetValue(clave, out var marcas)) franjas.Add(clave, marcas = new SortedSet<int>());
        marcas.Add(Mathf.RoundToInt(corto * 4f));
    }

    static void Triangulo(List<Vector3> puntos, List<int> caras, Vector3 a, Vector3 b, Vector3 c)
    {
        float orientacion = Vector3.Cross(b - a, c - a).y;
        if (Mathf.Abs(orientacion) < .001f) return;
        int i = puntos.Count;
        puntos.Add(a);
        puntos.Add(b);
        puntos.Add(c);
        caras.Add(i);
        caras.Add(i + (orientacion > 0 ? 1 : 2));
        caras.Add(i + (orientacion > 0 ? 2 : 1));
    }

    public void Liberar()
    {
        foreach (Mesh malla in mallas.Values)
            if (malla != null) Object.Destroy(malla);
        mallas.Clear();
    }
}
