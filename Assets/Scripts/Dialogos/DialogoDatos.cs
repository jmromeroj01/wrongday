using System;
using System.Collections.Generic;

// Estas clases solo describen cómo es un archivo de diálogo .json. No van en ningún objeto.

[Serializable]
public class DialogoDatos
{
    public string id;
    public List<EntradaDialogo> entradas = new List<EntradaDialogo>();   // Por dónde empieza la conversación
    public List<NodoDialogo> nodos = new List<NodoDialogo>();            // Todas las "frases" del diálogo
}

// Una entrada dice: "si se cumplen estas condiciones, empieza por este nodo".
// Se mira de arriba abajo y gana la primera que se cumpla.
[Serializable]
public class EntradaDialogo
{
    public List<string> condiciones = new List<string>();
    public string nodo;                                  // Nodo por el que empieza
    public List<string> azar = new List<string>();       // Si tiene nodos aquí, elige uno al azar
}

// Un nodo es una frase que dice el NPC o el jugador, y a dónde va después
[Serializable]
public class NodoDialogo
{
    public string id;
    public string quien;                                 // "npc" (por defecto) o "jugador"
    public string texto;
    public List<string> efectos = new List<string>();    // Cosas que pasan al mostrarse (misiones, dinero...)
    public string siguiente;                             // Nodo siguiente si no hay opciones ("" = fin)
    public List<OpcionDialogo> opciones = new List<OpcionDialogo>();
}

// Una opción que puede elegir el jugador
[Serializable]
public class OpcionDialogo
{
    public string texto;                                 // Lo que se ve en el menú
    public string dice;                                  // Lo que dice el jugador en voz alta (opcional)
    public string ir;                                    // Nodo al que va ("" = fin)
    public List<string> condiciones = new List<string>();
    public List<string> efectos = new List<string>();
}
