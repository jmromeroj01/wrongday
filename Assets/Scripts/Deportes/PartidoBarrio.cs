using UnityEngine;

// Coordenadas en metros sobre la pista. Los locales atacan hacia X positiva.
internal sealed class PartidoBarrio
{
    public const float Fondo = 18, Banda = 10, Poste = 3.75f, Larguero = 2.65f;
    public int Seleccionado { get; private set; } = 1;
    readonly float dificultad;
    public void CambiarDefensor()
    {
        if (dueno < 0 || dueno >= 4) Seleccionado = (Seleccionado + 1) % 4;
    }
    public enum Gesto { Ninguno, Toque, Disparo, Recorte, Entrada, Parada }
    public sealed class Futbolista
    {
        public Vector2 punto, velocidad, frente;
        public readonly Vector2 baseTactica;
        public readonly int sentido;
        public readonly bool portero;
        public float espera, duracionGesto, restanteGesto;
        public Gesto gesto;
        public Futbolista(int signo, Vector2 puesto, bool guarda)
        {
            sentido = signo;
            baseTactica = new Vector2(signo*puesto.x,signo*puesto.y);
            portero = guarda;
        }
        public void Animar(Gesto nuevo,float segundos)
        {
            gesto=nuevo;
            restanteGesto=duracionGesto=segundos;
        }
    }

    public readonly Futbolista[] equipo = new Futbolista[8];
    public Vector2 balon, velocidadBalon;
    public float altura = .14f, tiempo = 120, reposo, carga;
    public int dueno, locales, visitantes;
    public string aviso;
    public float aplauso, sonido;
    public bool Final => tiempo<=0;
    float vertical, inmunidad, posesion, fase;
    int ultimo;
    Vector2 recorte;

    public PartidoBarrio(int nivel)
    {
        dificultad = nivel * .5f;
        Vector2[] puestos={new(-16,0),new(-2,0),new(-6,5.5f),new(-5,-5.5f)};
        for(int i=0;i<8;i++) equipo[i]=new Futbolista(i<4?1:-1,puestos[i%4],i%4==0);
        Centro(1);
        aviso="Saque de centro · Atacas hacia la derecha";
    }
    void Centro(int sentido)
    {
        foreach(var f in equipo)
        {
            f.punto=f.baseTactica;
            f.velocidad=Vector2.zero;
            f.frente=new Vector2(f.sentido,0);
            f.restanteGesto=f.espera=0;
        }
        int saque=sentido==1?1:5;
        equipo[saque].punto=new Vector2(-sentido*.6f,0);
        Controlar(saque);
        balon=Vector2.zero;
        reposo=1.6f;
    }
    void Controlar(int indice)
    {
        dueno=ultimo=indice;
        if (indice < 4) Seleccionado = indice;
        velocidadBalon=Vector2.zero;
        altura=.14f; vertical=posesion=carga=0;
        inmunidad=.28f;
    }
    public void Regate(Vector2 movimiento,Vector2 objetivo)
    {
        var f=equipo[Seleccionado];
        if(reposo>0 || Final || f.espera>0) return;
        if(dueno==Seleccionado)
        {
            Vector2 lateral=new(-f.frente.y,f.frente.x);
            float signo=Vector2.Dot(movimiento.sqrMagnitude>.1f?movimiento:objetivo-f.punto,lateral)<0?-1:1;
            recorte=(f.frente*.35f+lateral*signo).normalized;
            f.Animar(Gesto.Recorte,.40f);
            f.espera=1.55f; inmunidad=.48f;
        }
        else
        {
            recorte=(balon-f.punto).normalized;
            f.Animar(Gesto.Entrada,.32f); f.espera=1.05f;
        }
    }
    public void Pasar(Vector2 objetivo)
    {
        if(dueno==Seleccionado && reposo<=0 && !Final) Pase(Seleccionado,objetivo-equipo[Seleccionado].punto);
    }
    void Pase(int indice,Vector2 rumbo)
    {
        var f=equipo[indice];
        int mejor=-1; float nota=float.NegativeInfinity;
        for(int j=0;j<equipo.Length;j++)
        {
            var otro=equipo[j];
            if(j==indice || otro.sentido!=f.sentido || (otro.portero && indice >= 4)) continue;
            var delta=otro.punto-f.punto;
            float valor=Vector2.Dot(delta.normalized,rumbo.normalized)*4f
                +Mathf.Min(4,DistanciaRival(j))*.35f-delta.magnitude*.035f;
            if(valor>nota){nota=valor;mejor=j;}
        }
        if(mejor<0) return;
        var receptor=equipo[mejor];
        float distancia=Vector2.Distance(f.punto,receptor.punto);
        Golpear(indice,receptor.punto+receptor.velocidad*Mathf.Min(.65f,distancia/12),
            Mathf.Clamp(7+distancia*.55f,8,17),.65f,false);
    }
    public void Tirar(Vector2 objetivo)
    {
        if(dueno==Seleccionado && reposo<=0 && !Final)
            Golpear(Seleccionado,objetivo,Mathf.Lerp(12,26,carga),Mathf.Lerp(1.25f,4.7f,carga),true);
    }
    void Golpear(int indice,Vector2 destino,float fuerza,float elevacion,bool tiro)
    {
        var f=equipo[indice];
        Vector2 rumbo=(destino-f.punto).normalized;
        if(rumbo==Vector2.zero) rumbo=f.frente;
        f.frente=rumbo; f.Animar(tiro?Gesto.Disparo:Gesto.Toque,tiro?.50f:.30f);
        balon=f.punto+rumbo*.65f;
        velocidadBalon=rumbo*fuerza; vertical=elevacion; altura=.18f;
        ultimo=indice; dueno=-1; inmunidad=.24f; carga=0; sonido=tiro?1:.6f;
    }
    float DistanciaRival(int indice)
    {
        float d=float.PositiveInfinity;
        foreach(var rival in equipo)
            if(rival.sentido!=equipo[indice].sentido) d=Mathf.Min(d,Vector2.Distance(rival.punto,equipo[indice].punto));
        return d;
    }
    int Presiona(int sentido)
    {
        int mejor=-1;float d=float.PositiveInfinity;
        for(int i=0;i<8;i++)
        {
            var f=equipo[i];
            if(f.sentido!=sentido || f.portero || i==Seleccionado) continue;
            float dist=(f.punto-balon).sqrMagnitude;
            if(dist<d){d=dist;mejor=i;}
        }
        return mejor;
    }
    Vector2 ObjetivoIA(int i,int perseguidor)
    {
        var f=equipo[i];int s=f.sentido;
        if(f.portero)
        {
            if(dueno<0 && balon.x*s < -Fondo+4 && Mathf.Abs(balon.y)<4) return balon;
            return new Vector2(s*(-Fondo+1.15f+Mathf.Clamp((Fondo-balon.x*s)*.035f,0,1.1f)),
                Mathf.Clamp(balon.y*.36f,-Poste+.35f,Poste-.35f));
        }
        if(i==dueno)
            return new Vector2(s*(Fondo-1),f.punto.y*.52f+Mathf.Sin(fase*1.1f+i)*1.25f);
        bool atacamos=dueno>=0 && equipo[dueno].sentido==s;
        if(!atacamos && i==perseguidor) return balon + (dueno < 0 ? velocidadBalon : equipo[dueno].velocidad) * (s < 0 ? .12f + dificultad*.3f : .12f);
        if(atacamos)
        {
            float carril=i%4==1?0:f.baseTactica.y;
            return new Vector2(Mathf.Clamp(balon.x+s*(i%4==3?-2:5),-Fondo+3,Fondo-3),
                Mathf.Clamp(carril+.15f*balon.y,-Banda+1,Banda-1));
        }
        return Vector2.Lerp(f.baseTactica,new Vector2(balon.x-s*3,balon.y*.6f+f.baseTactica.y*.6f),.58f);
    }
    public void Avanzar(float dt,Vector2 mando,bool sprint,bool cargando)
    {
        if(Final) return;
        aplauso=Mathf.Max(0,aplauso-dt);
        if(reposo>0){reposo-=dt;return;}
        tiempo=Mathf.Max(0,tiempo-dt); fase+=dt;
        if(Final){aviso=locales==visitantes?"Empate":locales>visitantes?"¡Victoria del barrio!":"Victoria visitante";return;}
        inmunidad-=dt; posesion+=dt;
        if(cargando && dueno==Seleccionado) carga=Mathf.Clamp01(carga+dt*1.15f);
        int azul=Presiona(1),rojo=Presiona(-1);
        for(int i=0;i<8;i++)
        {
            var f=equipo[i];
            f.espera-=dt; f.restanteGesto=Mathf.Max(0,f.restanteGesto-dt);
            Vector2 intencion=i==Seleccionado?mando:Vector2.ClampMagnitude(ObjetivoIA(i,f.sentido>0?azul:rojo)-f.punto,1);
            float ritmo=i==Seleccionado?(sprint?6.4f:4.65f):f.portero?4.7f:4.25f;
            if(i==Seleccionado && f.restanteGesto>0 && (f.gesto==Gesto.Recorte || f.gesto==Gesto.Entrada))
            { intencion=recorte;ritmo=7.6f; }
            if (i >= 4) ritmo *= .9f + .55f * dificultad;
            if(dueno==i) ritmo*=.9f;
            f.velocidad=Vector2.MoveTowards(f.velocidad,intencion*ritmo,dt*23);
            f.punto=Limitar(f.punto+f.velocidad*dt);
            if(f.velocidad.sqrMagnitude>.12f && !(f.gesto==Gesto.Disparo && f.restanteGesto>.2f))
                f.frente=f.velocidad.normalized;
        }
        for(int i=0;i<8;i++) for(int j=i+1;j<8;j++)
        {
            var a=equipo[i];var b=equipo[j];var delta=a.punto-b.punto;
            float d=delta.magnitude;
            if(d>=.62f) continue;
            var separar=(d>.001f?delta/d:Vector2.up)*((.62f-d)*.5f);
            a.punto=Limitar(a.punto+separar);b.punto=Limitar(b.punto-separar);
        }
        if(dueno<0){BalonLibre(dt);return;}
        var guia=equipo[dueno];
        balon=guia.punto+guia.frente*(.48f+.12f*Mathf.Sin(fase*11));
        if(dueno!=Seleccionado && posesion>.34f)
        {
            float dPorteria=Fondo-guia.punto.x*guia.sentido;
            if(!guia.portero && dPorteria<8+4*dificultad && Mathf.Abs(guia.punto.y)<6)
            {
                var meta=new Vector2(guia.sentido*(Fondo+.4f),equipo[guia.sentido>0?4:0].punto.y>0?-1.65f:1.65f);
                Golpear(dueno,meta,14+7*dificultad,2.1f,true);return;
            }
            if(guia.portero || posesion>2.6f || DistanciaRival(dueno)<1.9f && posesion>.85f-.45f*dificultad)
            { Pase(dueno,Vector2.right*guia.sentido);return; }
        }
        if(inmunidad>0) return;
        for(int i=0;i<8;i++)
        {
            var f=equipo[i];
            if(f.sentido==guia.sentido || f.espera>0 && i!=Seleccionado) continue;
            if(i==Seleccionado && !(f.gesto==Gesto.Entrada && f.restanteGesto>0)) continue;
            if(Vector2.Distance(f.punto,balon)>(f.portero?1.15f:.83f)) continue;
            if(i!=Seleccionado){f.Animar(Gesto.Entrada,.3f); f.espera=1.2f;}
            Controlar(i); inmunidad=.7f;break;
        }
    }
    static Vector2 Limitar(Vector2 p) => new(Mathf.Clamp(p.x,-Fondo+.22f,Fondo-.22f),Mathf.Clamp(p.y,-Banda+.2f,Banda-.2f));
    void BalonLibre(float dt)
    {
        Vector2 antes=balon;
        balon+=velocidadBalon*dt;
        vertical-=9.81f*dt;altura+=vertical*dt;
        if(altura<=.14f){altura=.14f;vertical=Mathf.Abs(vertical)>.9f?-vertical*.33f:0;}
        velocidadBalon=Vector2.MoveTowards(velocidadBalon,Vector2.zero,dt*(altura<.17f?3.5f:.35f));
        for(int i=0;i<8;i++)
        {
            var f=equipo[i];
            if(i==ultimo && inmunidad>0) continue;
            Vector2 paso=balon-antes;
            float t=Mathf.Clamp01(Vector2.Dot(f.punto-antes,paso)/Mathf.Max(.0001f,paso.sqrMagnitude));
            float radio=(f.portero?.94f:.48f) + (i>=4 ? .22f*dificultad : 0);
            if(altura>(f.portero?1.8f:.85f) || Vector2.Distance(f.punto,antes+paso*t)>radio) continue;
            if(f.portero){f.Animar(Gesto.Parada,.52f);sonido=.65f;}
            Controlar(i);return;
        }
        if(Mathf.Abs(balon.x)>Fondo && Mathf.Abs(balon.y)<Poste && altura<Larguero)
        {
            bool local=balon.x>0;
            if(local)locales++;else visitantes++;
            aviso=local?"¡Gol del barrio!":"Gol visitante";
            Centro(local?-1:1);reposo=2.3f;aplauso=2.8f;return;
        }
        if(Mathf.Abs(balon.x)<=Fondo && Mathf.Abs(balon.y)<=Banda) return;
        bool fondo=Mathf.Abs(balon.x)>Fondo;
        int sentido=-equipo[ultimo].sentido;
        bool esquina=fondo && Mathf.Sign(balon.x)==sentido;
        Vector2 puesta=fondo?(esquina?new Vector2(Mathf.Sign(balon.x)*(Fondo-.5f),Mathf.Sign(balon.y)*(Banda-.5f)):
            new Vector2(-sentido*(Fondo-2),0)):Limitar(balon);
        int receptor=-1;float cerca=float.PositiveInfinity;
        for(int i=0;i<8;i++)
        {
            var f=equipo[i];
            if(f.sentido!=sentido || f.portero!=(fondo && !esquina)) continue;
            float dist=(f.punto-puesta).sqrMagnitude;
            if(dist<cerca){cerca=dist;receptor=i;}
        }
        equipo[receptor].punto=balon=puesta;
        equipo[receptor].velocidad=Vector2.zero;
        Controlar(receptor);reposo=.9f;
        aviso=esquina?"Córner":fondo?"Saque de puerta":"Saque de banda";
    }
}
