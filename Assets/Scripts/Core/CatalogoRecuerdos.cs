using System;
using UnityEngine;

namespace SendaDeAnimas
{
    /// <summary>Los ocho recuerdos del GDD (2.4) con su ilustración en sepia y su texto.</summary>
    [CreateAssetMenu(menuName = "Senda de Ánimas/Catálogo de recuerdos")]
    public class CatalogoRecuerdos : ScriptableObject
    {
        [Serializable]
        public class Recuerdo
        {
            public string id;
            public string titulo;
            [TextArea(2, 5)] public string texto;
            public Sprite ilustracion;
            public Sprite icono;
        }

        public Recuerdo[] recuerdos;

        static CatalogoRecuerdos _i;
        public static CatalogoRecuerdos Instancia => _i != null ? _i : (_i = Resources.Load<CatalogoRecuerdos>("CatalogoRecuerdos"));

        public Recuerdo Buscar(string id)
        {
            foreach (var r in recuerdos) if (r.id == id) return r;
            return null;
        }
    }
}
