using UnityEngine;
using UnityEngine.Audio;

namespace SendaDeAnimas
{
    /// <summary>Todos los clips del juego en un solo asset (Assets/Resources/BancoSonidos.asset).</summary>
    [CreateAssetMenu(menuName = "Senda de Ánimas/Banco de sonidos")]
    public class BancoSonidos : ScriptableObject
    {
        [Header("Mixer")]
        public AudioMixer mixer;
        public AudioMixerGroup grupoMusica, grupoEfectos, grupoAmbiente, grupoVoces, grupoUI;

        [Header("Música")]
        public AudioClip musicaMenu, musicaEntremedio, musicaTension, musicaPersecucion, musicaCancionCuna, musicaFinAmanecer;
        public AudioClip stingerSusto, stingerMuerte, stingerRecuerdo, stingerNivelCompletado;

        [Header("Ambiente")]
        public AudioClip ambViento, ambGrillos, ambRio, ambCasaVacia, relojTic, ambMonte;

        [Header("Juan")]
        public AudioClip[] pasosTierra, pasosAgua, pasosMadera, forcejeo;
        public AudioClip salto, aterrizaje, agacharse, respiracionLoop, contenerRespiracion, jadeo, latidosLoop, latidosRapidosLoop,
            golpeHerido, muerteLlorona, muerteLloronaTierra, muerteSombras, arrastreLoop;

        [Header("Objetos")]
        public AudioClip farolEncender, farolApagar, farolLlamaLoop, farolSinCombustible, recogerLata, recogerObjeto, recogerRecuerdo,
            recogerBotella, recogerCopal, beber, destapar, copalUsar, altarGuardar, reaparecer, esconderVegetacion, salirVegetacion,
            esconderBarril, puerta;

        [Header("Hachi")]
        public AudioClip[] ladridos, pasosPerro;
        public AudioClip ladridoRevelar, grunido, olfatear, gemido;

        [Header("La Llorona")]
        public AudioClip[] lamentos;
        public AudioClip lloronaGrito, lloronaLlantoLoop, lloronaAturdida, lloronaAtrapa;

        [Header("La Lechuza")]
        public AudioClip lechuzaAleteoLoop, lechuzaChillido, lechuzaPicada;

        [Header("El Nahual")]
        public AudioClip nahualLadridoFalso, nahualRevelacion, nahualGrunido;

        [Header("El Charro Negro y el pueblo")]
        public AudioClip charroCascosLoop, charroRisa, charroEspuelas;
        public AudioClip musicaCantina, musicaCantinaDistorsionada, musicaFinFiestaEterna, ambCantina, ambFiesta;

        [Header("Sombras")]
        public AudioClip sombrasSusurrosLoop, sombraAgarrar, sombraDisipar;

        [Header("Interfaz")]
        public AudioClip uiMover, uiSeleccionar, uiAtras, uiPausa, uiRecuerdo;

        static BancoSonidos _instancia;
        public static BancoSonidos Instancia => _instancia != null ? _instancia : (_instancia = Resources.Load<BancoSonidos>("BancoSonidos"));
    }
}
