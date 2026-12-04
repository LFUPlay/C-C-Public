using UnityEngine;
using CC.Core;
using CC.Systems.SaveLoad;

namespace CC.Systems.Room
{
    public class StudioSignController : MonoBehaviour
    {
        [SerializeField] private TextMesh signText;

        private void Awake()
        {
            if (signText == null)
            {
                signText = GetComponent<TextMesh>();
            }
        }

        private void OnEnable()
        {
            EventBus.OnProfileUpdated += UpdateSign;
        }

        private void OnDisable()
        {
            EventBus.OnProfileUpdated -= UpdateSign;
        }

        private void Start()
        {
            UpdateSign();
        }

        public void UpdateSign()
        {
            if (signText == null) return;

            var saveMgr = SaveManager.Instance;
            string studio = saveMgr != null ? saveMgr.Profile.studioName : "C&C Studio";
            signText.text = $"<b>{studio}</b>\n<size=18>Dev & Art Room</size>";
        }
    }
}
