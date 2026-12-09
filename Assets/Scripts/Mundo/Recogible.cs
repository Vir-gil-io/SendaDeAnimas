using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>
    /// Latas de petróleo y copal (se recogen al tocarlos), botellas de la tentación y recuerdos (con E).
    /// </summary>
    public class Recogible : Interactuable
    {
        public enum Tipo { Lata, Copal, Botella, Recuerdo }
        public Tipo tipo;

        [Header("Recuerdo")]
        public string idRecuerdo;
        public string titulo;
        [TextArea] public string texto;
        public Sprite ilustracion;

        [Header("Flotar")]
        public float amplitud = 0.06f;

        Vector3 _base;
        bool _tomado;
        static bool _copalExplicado;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarExplicacion() { _copalExplicado = false; }

        void Start()
        {
            _base = transform.position;
            if (tipo == Tipo.Recuerdo && DatosPartida.Actual.recuerdosObtenidos.Contains(idRecuerdo)) gameObject.SetActive(false);
            if (string.IsNullOrEmpty(accion) || accion == "Interactuar")
                accion = tipo == Tipo.Botella ? "Beber" : tipo == Tipo.Recuerdo ? "Recordar" : "Recoger";
        }

        void Update()
        {
            if (tipo == Tipo.Recuerdo || tipo == Tipo.Copal)
                transform.position = _base + Vector3.up * (Mathf.Sin(Time.time * 2f) * amplitud);
        }

        public override bool Disponible(JuanControlador juan) =>
            base.Disponible(juan) && !_tomado && (tipo == Tipo.Botella || tipo == Tipo.Recuerdo);

        public override float Prioridad => tipo == Tipo.Recuerdo ? 1f : 0f;

        void OnTriggerEnter2D(Collider2D o)
        {
            if (_tomado || (tipo != Tipo.Lata && tipo != Tipo.Copal)) return;
            var juan = o.GetComponent<JuanControlador>();
            if (juan == null || juan.Muerto) return;
            if (tipo == Tipo.Copal)
            {
                if (DatosPartida.Actual.copal >= 2) { Juego.I?.Hud?.Mensaje("No puedes cargar más copal."); return; }
                DatosPartida.Actual.copal++;
                DatosPartida.Actual.nivel.copalRecogido++;
                AudioJuego.I.Sfx(AudioJuego.B.recogerCopal, transform.position);
                if (!_copalExplicado)
                {
                    _copalExplicado = true;
                    Juego.I?.Hud?.Pista("Copal: cuando una leyenda esté cerca, " + ControlesTactiles.T("pulsa Q (LB)", "toca COPAL") + " para aturdirla 5 segundos. Puedes cargar dos.", 8f);
                }
                else Juego.I?.Hud?.Mensaje(ControlesTactiles.T("+1 copal (Q para usarlo).", "+1 copal (botón COPAL para usarlo)."));
            }
            else
            {
                if (juan.farol != null) juan.farol.Recargar(45f);
                DatosPartida.Actual.nivel.latas++;
                AudioJuego.I.Sfx(AudioJuego.B.recogerLata, transform.position);
                Juego.I?.Hud?.Mensaje("+45 s de petróleo para el farol.");
            }
            Tomar();
        }

        public override void Interactuar(JuanControlador juan)
        {
            if (_tomado) return;
            if (tipo == Tipo.Botella)
            {
                AudioJuego.I.Sfx(AudioJuego.B.recogerBotella, transform.position, 0.8f);
                juan.Beber();
                Tomar();
            }
            else if (tipo == Tipo.Recuerdo)
            {
                juan.Recoger();
                AudioJuego.I.Sfx(AudioJuego.B.recogerRecuerdo, transform.position);
                var d = DatosPartida.Actual;
                if (!d.recuerdosObtenidos.Contains(idRecuerdo)) { d.recuerdosObtenidos.Add(idRecuerdo); d.nivel.voluntadRecuerdos += d.SumarVoluntad(10); }
                Juego.I?.MostrarRecuerdo(this);
                Tomar();
            }
        }

        void Tomar()
        {
            _tomado = true;
            gameObject.SetActive(false);
        }
    }
}
