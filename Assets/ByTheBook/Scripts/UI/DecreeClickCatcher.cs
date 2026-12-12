using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ByTheBook
{
    /// <summary>Lets a click anywhere on the Day Intro screen advance the decree. Added automatically.</summary>
    public class DecreeClickCatcher : MonoBehaviour, IPointerClickHandler
    {
        public Action onClick;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                onClick?.Invoke();
        }
    }
}
