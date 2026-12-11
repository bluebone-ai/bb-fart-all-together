using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    // Scrolls a RawImage texture sideways (menu and loading-screen waves).
    [RequireComponent(typeof(RawImage))]
    public sealed class UVScroll : MonoBehaviour
    {
        public Vector2 speed;

        private RawImage image;

        private void Awake()
        {
            image = GetComponent<RawImage>();
            if (image.texture)
                image.texture.wrapMode = TextureWrapMode.Repeat;
        }

        private void Update()
        {
            Rect uv = image.uvRect;
            uv.position += speed * Time.unscaledDeltaTime;
            uv.x = Mathf.Repeat(uv.x, 1f);
            uv.y = Mathf.Repeat(uv.y, 1f);
            image.uvRect = uv;
        }
    }
}
