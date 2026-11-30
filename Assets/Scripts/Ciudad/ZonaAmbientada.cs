using System;
using UnityEngine;
using UnityEngine.Rendering;

// Las mallas, los materiales y las transformaciones se resuelven en el editor.
// Un lote abarca una sola especie y una pequeña celda espacial.
public sealed class ZonaAmbientada : ScriptableObject
{
    [Serializable]
    public sealed class Lote
    {
        public Mesh malla;
        public Material material;
        public int submalla;
        public Bounds limites;
        public bool sombra;
        public float alcance;
        public Matrix4x4[] poses;
    }

    public int ejemplares;
    public Lote[] lotes;

    public void Dibujar(Camera camara, Plane[] planos)
    {
        Vector3 ojo = camara.transform.position;
        foreach (var lote in lotes)
        {
            if (lote.limites.SqrDistance(ojo) > lote.alcance * lote.alcance ||
                !GeometryUtility.TestPlanesAABB(planos, lote.limites)) continue;
            var parametros = new RenderParams(lote.material)
            {
                camera = camara, worldBounds = lote.limites, receiveShadows = true,
                shadowCastingMode = lote.sombra ? ShadowCastingMode.On : ShadowCastingMode.Off,
                lightProbeUsage = LightProbeUsage.Off, renderingLayerMask = 1
            };
            if (SystemInfo.supportsInstancing && lote.material.enableInstancing)
                Graphics.RenderMeshInstanced(parametros, lote.malla, lote.submalla, lote.poses);
            else
                foreach (var pose in lote.poses)
                    Graphics.RenderMesh(parametros, lote.malla, lote.submalla, pose);
        }
    }
}
