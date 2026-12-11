using UnityEngine;

namespace FartTogether.Game
{
    // A bean rider (or a fan in the finish crowd). As in the original: idle squash-and-stretch bob,
    // random blinking, a squash while tooting, and the bum turning red as the rider heats up.
    public sealed class BeanCharacter : MonoBehaviour
    {
        public Renderer body;
        public Transform[] eyes;
        public GameObject robotParts;
        public Renderer[] bum;
        public Color hotColor;

        public bool Tooting { get; set; }

        private Vector3 baseScale;
        private Vector3[] eyeScales;
        private float phase, nextBlink, blink, toot, heat;
        private Color bodyColor = Color.white;
        private MaterialPropertyBlock bumBlock;

        private void Awake()
        {
            baseScale = transform.localScale;
            phase = Random.value * 10f;
            nextBlink = Random.Range(1f, 4f);
            eyeScales = new Vector3[eyes != null ? eyes.Length : 0];
            for (int i = 0; i < eyeScales.Length; i++)
                eyeScales[i] = eyes[i] ? eyes[i].localScale : Vector3.one;
        }

        // Paints body, belly, bums and cheeks through property blocks (materials stay shared).
        public void Paint(Color color, bool robot)
        {
            bodyColor = color;
            Color belly = Color.Lerp(color, Color.white, .45f);
            Color cheek = robot ? Color.Lerp(color, Color.black, .3f) : new Color32(255, 137, 105, 255);
            var block = new MaterialPropertyBlock();
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            {
                Material material = part.sharedMaterial;
                if (!material)
                    continue;
                Color tint;
                switch (material.name)
                {
                    case "M_BeanBody": tint = color; break;
                    case "M_BeanBelly": tint = belly; break;
                    case "M_Cheek": tint = cheek; break;
                    default: continue;
                }
                block.SetColor("_Color", tint);
                part.SetPropertyBlock(block);
            }
            if (robotParts)
                robotParts.SetActive(robot);
            ApplyHeat();
        }

        public void SetHeat(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Abs(clamped - heat) < .01f)
                return;
            heat = clamped;
            ApplyHeat();
        }

        private void ApplyHeat()
        {
            if (bum == null)
                return;
            bumBlock ??= new MaterialPropertyBlock();
            bumBlock.SetColor("_Color", Color.Lerp(bodyColor, hotColor, heat * heat));
            foreach (Renderer r in bum)
                if (r)
                    r.SetPropertyBlock(bumBlock);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            toot = Mathf.MoveTowards(toot, Tooting ? 1f : 0f, dt * 6f);

            // Idle bob plus a jittery squash while tooting.
            float t = Time.time * 6f + phase;
            float bob = Mathf.Sin(t) * .04f;
            float shake = toot * (.08f + Mathf.Sin(Time.time * 40f + phase) * .04f);
            transform.localScale = new Vector3(
                baseScale.x * (1f - bob * .5f + shake * .6f),
                baseScale.y * (1f + bob - shake),
                baseScale.z * (1f - bob * .5f + shake * .6f));

            // Blink: squash the eyes vertically for a moment every few seconds.
            nextBlink -= dt;
            if (nextBlink <= 0f)
            {
                blink = .14f;
                nextBlink = Random.Range(1.5f, 4.5f);
            }
            blink = Mathf.Max(0f, blink - dt);
            float eyeY = blink > 0f ? .15f : 1f;
            for (int i = 0; i < eyeScales.Length; i++)
                if (eyes[i])
                    eyes[i].localScale = new Vector3(eyeScales[i].x, eyeScales[i].y * eyeY, eyeScales[i].z);
        }
    }
}
