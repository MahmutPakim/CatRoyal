using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>Karartmaya dokunmayı yöneticiye iletir (S1-14). Karartma, en üstteki pencerenin altındaki her şeyi örter.</summary>
    internal sealed class KarartmaDokunmasi : MonoBehaviour, IPointerClickHandler
    {
        internal Action Dokunuldu;

        public void OnPointerClick(PointerEventData veri) => Dokunuldu?.Invoke();
    }
}
