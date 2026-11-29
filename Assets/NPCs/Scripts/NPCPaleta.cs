using System;
using UnityEngine;

[Serializable]
public struct NPCApariencia
{
    public int piel, pelo, ojos, chaqueta, pantalon, camisa, zapatos, detalle;
    public NPCPeinado peinado;
    public NPCVello vello;
    public NPCTocado tocado;
    public bool gafas;
    [Range(.94f, 1.06f)] public float altura;
}

public enum NPCPeinado { Original, Corto, Raya, Rapado, Calvo }
public enum NPCVello { Ninguno, Bigote, Perilla, Barba }
public enum NPCTocado { Ninguno, AlaCorta, Gorra, AlaAncha }

public sealed class NPCPaleta : ScriptableObject
{
    public Material[] piel, sombra, uñas, labios, pelo, ojos, chaqueta, forro, pantalon, camisa, zapatos, suela, detalle;
    public Mesh[] mallas;
}
