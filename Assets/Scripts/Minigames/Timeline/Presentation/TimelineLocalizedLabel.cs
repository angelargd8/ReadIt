using TMPro;
using UnityEngine;

namespace Game.Minigames.Timeline
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class TimelineLocalizedLabel : MonoBehaviour
    {
        [SerializeField] private string spanish;
        [SerializeField] private string english;

        private void OnEnable()
        {
            GetComponent<TextMeshProUGUI>().text = GameLanguage.Choose(spanish, english);
        }
    }
}
