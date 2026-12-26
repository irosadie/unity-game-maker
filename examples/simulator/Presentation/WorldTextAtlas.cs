using UnityEngine;

namespace Example
{
    public sealed class WorldTextAtlas : MonoBehaviour
    {
        public Font font;
        public Material worldText;

        void OnEnable()
        {
            Font.textureRebuilt += UpdateAtlas;
            UpdateAtlas(font);
        }

        void OnDisable() => Font.textureRebuilt -= UpdateAtlas;

        void UpdateAtlas(Font active)
        {
            if (active == font && font && worldText) worldText.mainTexture = font.material.mainTexture;
        }
    }
}
