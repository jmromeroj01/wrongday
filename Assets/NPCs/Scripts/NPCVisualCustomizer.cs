using UnityEngine;

[DisallowMultipleComponent]
public sealed class NPCVisualCustomizer : MonoBehaviour
{
    [SerializeField, HideInInspector] NPCPaleta paleta;
    [SerializeField, HideInInspector] SkinnedMeshRenderer cuerpo;
    [SerializeField, HideInInspector] Transform modelo;
    [SerializeField, HideInInspector] GameObject[] vello, tocados;
    [SerializeField, HideInInspector] GameObject gafas;
    [SerializeField, HideInInspector] string[] ranuras;
    [SerializeField, HideInInspector] Vector3 escalaBase = Vector3.one;
    [Tooltip("La semilla solo se usa al pulsar Generar apariencia. Se guarda el resultado en el Inspector.")]
    [SerializeField] int semilla = 10;
    public NPCApariencia apariencia;

    public void Configurar(NPCPaleta colores, SkinnedMeshRenderer malla, Transform raiz, string[] materiales,
                          GameObject[] barbas, GameObject[] sombreros, GameObject lentes)
    {
        paleta = colores;
        cuerpo = malla;
        modelo = raiz;
        escalaBase = raiz.localScale;
        ranuras = materiales;
        vello = barbas;
        tocados = sombreros;
        gafas = lentes;
    }

    void Awake() => Aplicar();

    void Start()
    {
        if (modelo != null && modelo.TryGetComponent(out Animator animator) && animator.runtimeAnimatorController != null)
            animator.SetBool("IsGrounded",true);
    }

    public void Aplicar()
    {
        if (paleta == null || cuerpo == null || modelo == null) return;
        var a = apariencia;
        cuerpo.sharedMesh = paleta.mallas[Mathf.Clamp((int)a.peinado,0,paleta.mallas.Length-1)];
        var materiales = cuerpo.sharedMaterials;
        if (materiales.Length != ranuras.Length) System.Array.Resize(ref materiales, ranuras.Length);
        for (int i = 0; i < ranuras.Length; i++)
            materiales[i] = ranuras[i] switch
            {
                "M_Piel" => Elegir(paleta.piel,a.piel),
                "M_PielOscura" => Elegir(paleta.sombra,a.piel),
                "M_Una" => Elegir(paleta.uñas,a.piel),
                "M_Labios" => Elegir(paleta.labios,a.piel),
                "M_Pelo" => a.peinado == NPCPeinado.Calvo ? Elegir(paleta.piel,a.piel) : Elegir(paleta.pelo,a.pelo),
                "M_Iris" => Elegir(paleta.ojos,a.ojos),
                "M_Traje" => Elegir(paleta.chaqueta,a.chaqueta),
                "M_Raso" => Elegir(paleta.forro,a.chaqueta),
                "PantalonNPC" => Elegir(paleta.pantalon,a.pantalon),
                "M_Camisa" => Elegir(paleta.camisa,a.camisa),
                "M_Mocasin" or "M_Correa" => Elegir(paleta.zapatos,a.zapatos),
                "M_Suela" => Elegir(paleta.suela,a.zapatos),
                "M_Corbata" or "M_Panuelo" => Elegir(paleta.detalle,a.detalle),
                "M_Logo_CS" => Elegir(paleta.chaqueta,a.chaqueta),
                _ => materiales[i]
            };
        cuerpo.sharedMaterials = materiales;
        Activar(vello,(int)a.vello, Elegir(paleta.pelo,a.pelo));
        Activar(tocados,(int)a.tocado,null);
        if (gafas != null) gafas.SetActive(a.gafas);
        modelo.localScale = escalaBase * (a.altura > 0f ? a.altura : 1f);
    }

    static Material Elegir(Material[] opciones,int indice) => opciones[Mathf.Clamp(indice,0,opciones.Length-1)];

    static void Activar(GameObject[] opciones,int seleccion,Material material)
    {
        for (int i=0; i<opciones.Length; i++)
        {
            var opcion=opciones[i];
            bool activa=seleccion==i+1;
            opcion.SetActive(activa);
            if (activa && material != null) opcion.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
    }

    public void Generar(int valor)
    {
        if (paleta == null) return;
        semilla=valor;
        var r=new System.Random(semilla);
        int tono=r.Next(8);
        int camisa=r.Next(paleta.camisa.Length);
        var a = new NPCApariencia
        {
            piel=r.Next(paleta.piel.Length), pelo=r.Next(paleta.pelo.Length), ojos=r.Next(paleta.ojos.Length),
            chaqueta=tono, pantalon=r.Next(3)==0 ? r.Next(paleta.pantalon.Length) : tono, camisa=camisa,
            zapatos=r.Next(paleta.zapatos.Length), detalle=r.Next(paleta.detalle.Length),
            peinado=(NPCPeinado)r.Next(5), vello=(NPCVello)r.Next(4),
            tocado=r.Next(4)==0 ? (NPCTocado)r.Next(1,4) : NPCTocado.Ninguno, gafas=r.Next(4)==0,
            altura=.95f + r.Next(11)*.01f
        };
        apariencia=a;
        Aplicar();
    }

    public void Generar() => Generar(semilla);
}
