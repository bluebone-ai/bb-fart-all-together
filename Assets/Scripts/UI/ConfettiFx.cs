using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    // Screen-space confetti for the win screen, rebuilt from the original ConfettiFx:
    // two cannons fire from the bottom corners, fire again with a shower from the top,
    // then a second shower. Pieces are small coloured strips that spin, flip and fall.
    public sealed class ConfettiFx : MonoBehaviour
    {
        public int perCannon = 90;
        public int shower = 120;
        public float gravity = 1500f;
        public Color[] colors =
        {
            new Color(1f, .294f, .294f), new Color(1f, .788f, .235f), new Color(.42f, .831f, .145f),
            new Color(.161f, .714f, .965f), new Color(1f, .365f, .635f), new Color(.557f, .361f, .969f),
            new Color(1f, .541f, .239f), Color.white,
        };

        private sealed class Piece
        {
            public RectTransform rt;
            public Vector2 v;
            public float spin, flipSpeed, life, age, drag;
        }

        private readonly List<Piece> live = new List<Piece>();
        private readonly Stack<RectTransform> pool = new Stack<RectTransform>();
        private RectTransform area;

        private void Awake()
        {
            area = (RectTransform)transform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = area.offsetMax = Vector2.zero;
        }

        public void Burst()
        {
            transform.SetAsLastSibling();
            StopAllCoroutines();
            StartCoroutine(Show());
        }

        private IEnumerator Show()
        {
            Cannons(1f);
            yield return new WaitForSecondsRealtime(.35f);
            Cannons(.8f);
            Shower(shower / 2);
            yield return new WaitForSecondsRealtime(.9f);
            Shower(shower / 2);
        }

        private void Cannons(float power)
        {
            Rect r = area.rect;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 origin = new Vector2(r.center.x + side * r.width * .5f, r.yMin);
                for (int i = 0; i < perCannon; i++)
                {
                    // Aim up and inward, about 65 degrees from horizontal, +-20 degrees of spread.
                    float angle = (65f + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                    float speed = Random.Range(.9f, 1.6f) * r.height * 1.6f * power;
                    Vector2 v = new Vector2(-side * Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                    Spawn(origin, v, Random.Range(2.2f, 3.4f));
                }
            }
        }

        private void Shower(int count)
        {
            Rect r = area.rect;
            for (int i = 0; i < count; i++)
            {
                Vector2 p = new Vector2(r.center.x + Random.Range(-.5f, .5f) * r.width, r.yMax + Random.Range(0f, 200f));
                Spawn(p, new Vector2(Random.Range(-60f, 60f), Random.Range(-260f, -20f)), Random.Range(3f, 4.5f));
            }
        }

        private void Spawn(Vector2 position, Vector2 velocity, float life)
        {
            RectTransform rt = pool.Count > 0 ? pool.Pop() : NewPiece();
            rt.gameObject.SetActive(true);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(Random.Range(14f, 22f), Random.Range(8f, 11f)) * 1.4f;
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            rt.GetComponent<Image>().color = colors[Random.Range(0, colors.Length)];
            live.Add(new Piece
            {
                rt = rt, v = velocity, life = life, age = 0f,
                spin = Random.Range(-360f, 360f) * Random.Range(1f, 2.2f),
                flipSpeed = Random.Range(6f, 14f),
                drag = Random.Range(1f, 3f),
            });
        }

        private RectTransform NewPiece()
        {
            var go = new GameObject("Piece", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(area, false);
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            go.GetComponent<Image>().raycastTarget = false;
            return rt;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Piece p = live[i];
                p.age += dt;
                if (p.age >= p.life)
                {
                    p.rt.gameObject.SetActive(false);
                    pool.Push(p.rt);
                    live.RemoveAt(i);
                    continue;
                }
                p.v.y -= gravity * dt;
                p.v *= Mathf.Exp(-p.drag * dt);
                // Terminal fall speed keeps pieces fluttering instead of dropping like stones.
                p.v.y = Mathf.Max(p.v.y, -420f);
                p.rt.anchoredPosition += p.v * dt;
                p.rt.Rotate(0f, 0f, p.spin * dt);
                Vector3 s = p.rt.localScale;
                s.y = Mathf.Cos(p.age * p.flipSpeed);
                p.rt.localScale = s;
                float fade = Mathf.Clamp01((p.life - p.age) / .4f);
                Image img = p.rt.GetComponent<Image>();
                Color c = img.color;
                c.a = fade;
                img.color = c;
            }
        }
    }
}
