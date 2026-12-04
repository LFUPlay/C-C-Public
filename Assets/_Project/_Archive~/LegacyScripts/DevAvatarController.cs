using UnityEngine;
using CC.Core;
using CC.Systems.SaveLoad;

namespace CC.Systems.Character
{
    public class DevAvatarController : MonoBehaviour
    {
        [Header("Renderers")]
        [SerializeField] private MeshRenderer bodyRenderer;
        [SerializeField] private Transform hairTransform;

        private void OnEnable()
        {
            EventBus.OnProfileUpdated += RefreshAppearance;
        }

        private void OnDisable()
        {
            EventBus.OnProfileUpdated -= RefreshAppearance;
        }

        private void Start()
        {
            RefreshAppearance();
        }

        public void RefreshAppearance()
        {
            var saveMgr = SaveManager.Instance;
            PlayerGender gender = saveMgr != null ? saveMgr.Profile.playerGender : PlayerGender.Male;

            if (bodyRenderer != null)
            {
                // Male = Cool Cyan/Blue, Female = Chic Violet/Lavender
                bodyRenderer.material.color = gender == PlayerGender.Female
                    ? new Color(0.6f, 0.4f, 0.85f)
                    : new Color(0.25f, 0.55f, 0.85f);
            }

            if (hairTransform != null)
            {
                // Male = Short hair, Female = Long hair
                hairTransform.localScale = gender == PlayerGender.Female
                    ? new Vector3(0.95f, 0.75f, 1f)
                    : new Vector3(0.85f, 0.35f, 1f);
            }
        }
    }
}
