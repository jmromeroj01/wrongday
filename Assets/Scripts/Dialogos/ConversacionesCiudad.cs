using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
internal sealed class ConversacionesCiudad
{
    [Serializable]
    sealed class Vecino
    {
        public string nombre;
        public string aspecto;           // modelo femenino (Resources/Personajes/Femeninos); vacío = modelo base
        public DialogoDatos dialogo;
    }

    [SerializeField] Vecino[] vecinos;
    [SerializeField] string[] ofertas;
    const string SorteoHecho = "ciudad:ofertas-elegidas";

    public static ConversacionesCiudad Cargar(TextAsset archivo, int cantidad)
    {
        if (archivo == null) return null;
        var datos = JsonUtility.FromJson<ConversacionesCiudad>(archivo.text);
        if (datos?.vecinos == null || datos.vecinos.Length != cantidad)
        {
            Debug.LogError("[Ciudad] Falta una conversación por cada vecino configurado.");
            return null;
        }
        var progreso = Progreso.Instancia;
        // Estas claves usan guiones porque los dos puntos separan argumentos en las condiciones JSON.
        if (!progreso.Flag(SorteoHecho) && datos.ofertas != null && datos.ofertas.Length > 1)
        {
            var candidatas = new List<string>(datos.ofertas);
            for (int i = 0; i < 2; i++)
            {
                int indice = UnityEngine.Random.Range(0, candidatas.Count);
                progreso.PonerFlag(candidatas[indice], true);
                candidatas.RemoveAt(indice);
            }
            progreso.PonerFlag(SorteoHecho, true);
        }
        return datos;
    }

    public string Aspecto(int indice)
    {
        if (vecinos[indice].aspecto == null) return "";
        return vecinos[indice].aspecto;
    }

    public void Configurar(int indice, NpcDialogo npc)
    {
        var vecino = vecinos[indice];
        AñadirEncargos(vecino);
        vecino.dialogo.nodos.Add(new NodoDialogo { id="reaccion-incidente",
            texto="¿Has oído eso? Ahora no me siento a salvo. Hablamos cuando se calme todo.",
            opciones=new List<OpcionDialogo> { new OpcionDialogo {texto="Me voy."} } });
        npc.Configurar(vecino.nombre, vecino.dialogo);
    }

    static void AñadirEncargos(Vecino vecino)
    {
        var entradas = new List<EntradaDialogo>();
        var ofertas = new List<EntradaDialogo>();
        var dialogo = vecino.dialogo;
        dialogo.entradas ??= new List<EntradaDialogo>();
        foreach (var m in Progreso.Instancia.Catalogo)
        {
            if (string.IsNullOrEmpty(m.contacto) || m.destinos == null || m.destinos.Count<2) continue;
            string activa="mision:"+m.id+":activa";
            string Flag(int etapa) => "ruta-"+m.id+"-"+etapa;
            string Terminado(int etapa) => "flag:"+Flag(etapa);
            for (int i=0;i<m.destinos.Count;i++)
            {
                if (m.destinos[i]!=vecino.nombre) continue;
                bool final=i==m.destinos.Count-1;
                string nodo=m.id+"-"+i;
                var condiciones=new List<string> { activa, "!"+Terminado(i) };
                if (i>0) condiciones.Add(Terminado(i-1));
                entradas.Add(new EntradaDialogo { nodo=nodo, condiciones=condiciones });
                var efectos=new List<string> { "flag:"+Flag(i), "objetivo:"+m.id+":"+i };
                if(final) efectos.Add("mision:"+m.id+":completar");
                efectos.Add("guardar");
                dialogo.nodos.Add(new NodoDialogo { id=nodo,
                    texto=m.respuestas!=null && i<m.respuestas.Count ? m.respuestas[i] : m.titulo,
                    opciones=new List<OpcionDialogo>
                    {
                        new OpcionDialogo { texto=final ? "Cerrar el encargo · "+m.pago+" €" : "Continuar el encargo", efectos=efectos },
                        new OpcionDialogo { texto="Volveré en otro momento." }
                    } });
            }
            if(m.contacto!=vecino.nombre) continue;
            string inicio=m.id+"-oferta";
            var requisitos=new List<string> {"mision:"+m.id+":nunca"};
            if(!string.IsNullOrEmpty(m.anterior)) requisitos.Add("mision:"+m.anterior+":completada");
            ofertas.Add(new EntradaDialogo { nodo=inicio, condiciones=requisitos });
            dialogo.nodos.Add(new NodoDialogo { id=inicio,texto=m.encargo,
                opciones=new List<OpcionDialogo>
                {
                    new OpcionDialogo { texto="Aceptar · "+m.pago+" €",
                        efectos=new List<string> {"mision:"+m.id+":activar","guardar"} },
                    new OpcionDialogo { texto="Ahora no.",ir="saludo" }
                } });
        }
        int posicion=dialogo.entradas.FindIndex(e=>e.condiciones==null || e.condiciones.Count==0
            || (e.azar!=null && e.azar.Count>0));
        if(posicion<0) posicion=dialogo.entradas.Count;
        entradas.AddRange(ofertas);
        if(dialogo.entradas.Count==0) entradas.Add(new EntradaDialogo {nodo="saludo"});
        dialogo.entradas.InsertRange(posicion,entradas);
    }
}
