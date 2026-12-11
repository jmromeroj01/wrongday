using UnityEngine;

// Tipos de vivienda. "Automatico" elige uno según el edificio (siempre el mismo para el mismo edificio).
public enum EstiloVivienda { Automatico, Moderna, Familiar, Humilde, Lujo, Apartamento, Antigua }

// Lo que cambia entre un tipo de vivienda y otro: colores, suelos, muebles e iluminación.
// Los nombres de suelos y alfombras son materiales de Assets/Interiores/Materiales.
public class EstiloInterior
{
    public EstiloVivienda tipo;
    public Color paredSalon, paredDormitorio, paredCocina, techo;
    public string sueloSalon, sueloDormitorio, sueloCocina, sueloBano, paredBano, alfombra;
    public string sofa = "Sofa";
    public string sillaComedor = "DiningChair";
    public string lamparaTecho = "RoomLight";
    public bool camaDoble = true;
    public bool islaCocina;
    public bool cortinas = true;
    public Color colorCortinas = new Color(.75f, .68f, .55f);
    public Color colorLuz = new Color(1f, .84f, .66f);
    public float intensidadLuz = 1.6f;
    [Range(0, 1)] public float detalle = .7f;   // cuántos objetos pequeños se ponen (0 = casi vacío)
    public int plantas = 2;
    public bool juguetes;                          // vive una familia con niños

    public static EstiloInterior Crear(EstiloVivienda tipo)
    {
        EstiloInterior e = new EstiloInterior();
        e.tipo = tipo;
        e.techo = new Color(.93f, .92f, .9f);
        e.sueloBano = "Suelo_CeramicaBano";
        e.paredBano = "Pared_Azulejo";
        e.sueloCocina = "Suelo_BaldosaCocina";

        if (tipo == EstiloVivienda.Moderna)
        {
            e.paredSalon = new Color(.9f, .9f, .88f);
            e.paredDormitorio = new Color(.82f, .85f, .86f);
            e.paredCocina = new Color(.92f, .92f, .9f);
            e.sueloSalon = "Suelo_BaldosaGris";
            e.sueloDormitorio = "Suelo_ParquetClaro";
            e.sueloCocina = "Suelo_BaldosaGris";
            e.alfombra = "Alfombra_Rayas";
            e.sofa = "CornerSofa";
            e.sillaComedor = "Chair2";
            e.lamparaTecho = "CeilingLight";
            e.islaCocina = true;
            e.colorCortinas = new Color(.85f, .85f, .83f);
            e.colorLuz = new Color(1f, .93f, .82f);
            e.detalle = .6f;
            e.plantas = 3;
        }
        else if (tipo == EstiloVivienda.Familiar)
        {
            e.paredSalon = new Color(.93f, .86f, .72f);
            e.paredDormitorio = new Color(.78f, .86f, .92f);
            e.paredCocina = new Color(.95f, .92f, .82f);
            e.sueloSalon = "Suelo_ParquetMiel";
            e.sueloDormitorio = "Suelo_ParquetMiel";
            e.alfombra = "Alfombra_Persa";
            e.colorCortinas = new Color(.62f, .74f, .62f);
            e.detalle = .85f;
            e.juguetes = true;
        }
        else if (tipo == EstiloVivienda.Humilde)
        {
            e.paredSalon = new Color(.8f, .76f, .66f);
            e.paredDormitorio = new Color(.76f, .74f, .68f);
            e.paredCocina = new Color(.82f, .8f, .72f);
            e.sueloSalon = "Suelo_Linoleo";
            e.sueloDormitorio = "Suelo_Linoleo";
            e.sueloCocina = "Suelo_Linoleo";
            e.alfombra = "Alfombra_Gastada";
            e.sillaComedor = "Chair2";
            e.lamparaTecho = "Lamp";
            e.camaDoble = false;
            e.colorCortinas = new Color(.6f, .55f, .45f);
            e.colorLuz = new Color(1f, .8f, .58f);
            e.intensidadLuz = 1.2f;
            e.detalle = .35f;
            e.plantas = 1;
        }
        else if (tipo == EstiloVivienda.Lujo)
        {
            e.paredSalon = new Color(.95f, .93f, .88f);
            e.paredDormitorio = new Color(.88f, .84f, .78f);
            e.paredCocina = new Color(.95f, .95f, .93f);
            e.sueloSalon = "Suelo_Marmol";
            e.sueloDormitorio = "Suelo_ParquetOscuro";
            e.sueloCocina = "Suelo_Marmol";
            e.alfombra = "Alfombra_Persa";
            e.sofa = "CornerSofa";
            e.lamparaTecho = "CeilingLight";
            e.islaCocina = true;
            e.colorCortinas = new Color(.45f, .12f, .14f);
            e.colorLuz = new Color(1f, .86f, .7f);
            e.intensidadLuz = 1.9f;
            e.detalle = 1f;
            e.plantas = 4;
        }
        else if (tipo == EstiloVivienda.Antigua)
        {
            e.paredSalon = new Color(.72f, .62f, .48f);
            e.paredDormitorio = new Color(.7f, .66f, .56f);
            e.paredCocina = new Color(.86f, .82f, .7f);
            e.sueloSalon = "Suelo_ParquetOscuro";
            e.sueloDormitorio = "Suelo_ParquetOscuro";
            e.alfombra = "Alfombra_Persa";
            e.sillaComedor = "Chair1";
            e.lamparaTecho = "Lamp";
            e.colorCortinas = new Color(.5f, .3f, .2f);
            e.colorLuz = new Color(1f, .76f, .5f);
            e.intensidadLuz = 1.3f;
            e.detalle = .9f;
            e.plantas = 2;
        }
        else
        {
            // Apartamento: pequeño y práctico
            e.tipo = EstiloVivienda.Apartamento;
            e.paredSalon = new Color(.88f, .87f, .84f);
            e.paredDormitorio = new Color(.86f, .82f, .76f);
            e.paredCocina = new Color(.9f, .9f, .88f);
            e.sueloSalon = "Suelo_ParquetClaro";
            e.sueloDormitorio = "Suelo_ParquetClaro";
            e.alfombra = "Alfombra_Rayas";
            e.sillaComedor = "Chair2";
            e.camaDoble = true;
            e.detalle = .6f;
            e.plantas = 1;
        }
        return e;
    }

    // Elige un tipo según un número (por ejemplo el nombre del edificio), para casas y para pisos
    public static EstiloVivienda ParaCasa(int numero)
    {
        EstiloVivienda[] opciones = { EstiloVivienda.Familiar, EstiloVivienda.Moderna, EstiloVivienda.Humilde,
            EstiloVivienda.Antigua, EstiloVivienda.Lujo, EstiloVivienda.Familiar, EstiloVivienda.Moderna };
        return opciones[Mathf.Abs(numero) % opciones.Length];
    }

    public static EstiloVivienda ParaPiso(int numero)
    {
        EstiloVivienda[] opciones = { EstiloVivienda.Apartamento, EstiloVivienda.Humilde, EstiloVivienda.Moderna,
            EstiloVivienda.Antigua, EstiloVivienda.Apartamento, EstiloVivienda.Familiar };
        return opciones[Mathf.Abs(numero) % opciones.Length];
    }
}
