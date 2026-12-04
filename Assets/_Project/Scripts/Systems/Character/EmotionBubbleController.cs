using UnityEngine;

namespace CC.Systems.Character
{
    public enum EmotionType
    {
        None,
        Happy,      // 💖
        Idea,       // 💡
        Shocked,    // ❗
        Tired,      // 💦
        Sleeping,   // 💤
        Love        // 💕
    }

    /// <summary>
    /// Bridges heroine character emotion triggers to the 2D UI emotion bubble display.
    /// Safely decoupled to never interfere with character transform scale or positions.
    /// </summary>
    public class EmotionBubbleController : MonoBehaviour
    {
        public void ShowEmotion(EmotionType emotion, float duration = 2.5f)
        {
            HeroineUIEmotionBubble.Instance?.ShowEmotion(emotion, duration);
            HeroineStageDisplay.Instance?.SetExpression(emotion);
        }

        public void HideEmotion()
        {
            HeroineUIEmotionBubble.Instance?.HideEmotion();
        }
    }
}
