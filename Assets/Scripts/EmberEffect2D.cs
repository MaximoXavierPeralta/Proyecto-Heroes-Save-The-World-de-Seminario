using UnityEngine;

public class EmberEffect2D : MonoBehaviour
{
    [SerializeField] private int maxEmbers = 70;
    [SerializeField] private float areaWidth = 22f;
    [SerializeField] private float areaHeight = 10f;
    [SerializeField] private float riseSpeed = 0.85f;
    [SerializeField] private float swayAmplitude = 0.35f;
    [SerializeField] private float swayFrequency = 1.9f;
    [SerializeField] private float emberSize = 0.085f;
    [SerializeField] private int backSortingOrder = -15;
    [SerializeField] private int frontSortingOrder = 4;

    private struct Ember
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public Vector2 localPos;
        public float depth;
        public float speed;
        public float drift;
        public float phase;
        public Color baseColor;
    }

    private Ember[] embers;
    private Camera cachedCamera;
    private Texture2D pixelTexture;
    private Sprite pixelSprite;

    private void Start()
    {
        pixelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        pixelTexture.SetPixel(0, 0, Color.white);
        pixelTexture.Apply();
        pixelTexture.filterMode = FilterMode.Point;
        pixelSprite = Sprite.Create(pixelTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);

        cachedCamera = Camera.main;
        SyncToCamera();

        embers = new Ember[maxEmbers];
        float halfW = areaWidth * 0.5f;
        float halfH = areaHeight * 0.5f;

        for (int i = 0; i < maxEmbers; i++)
        {
            GameObject obj = new GameObject("Ember_" + i.ToString("00"));
            obj.transform.SetParent(transform, false);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = pixelSprite;
            float depth = Random.Range(0.45f, 1.15f);
            sr.sortingOrder = (i % 3 == 0) ? frontSortingOrder : backSortingOrder;

            Color c = Color.Lerp(
                new Color(1f, 0.35f, 0.05f, 0.85f),
                new Color(1f, 0.78f, 0.22f, 0.95f),
                Random.value);
            sr.color = c;

            float scale = emberSize * depth;
            obj.transform.localScale = new Vector3(scale, scale, 1f);

            Vector2 startPos = new Vector2(
                Random.Range(-halfW, halfW),
                Random.Range(-halfH, halfH));
            obj.transform.localPosition = new Vector3(startPos.x, startPos.y, 0f);

            embers[i] = new Ember
            {
                transform = obj.transform,
                renderer = sr,
                localPos = startPos,
                depth = depth,
                speed = riseSpeed * Random.Range(0.65f, 1.35f) * depth,
                drift = Random.Range(-0.25f, 0.25f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                baseColor = c
            };
        }
    }

    private void LateUpdate()
    {
        if (embers == null)
        {
            return;
        }

        SyncToCamera();

        float dt = Time.deltaTime;
        float halfW = areaWidth * 0.5f;
        float halfH = areaHeight * 0.5f;

        for (int i = 0; i < embers.Length; i++)
        {
            Ember e = embers[i];
            e.phase += swayFrequency * dt;
            e.localPos.y += e.speed * dt;
            e.localPos.x += (Mathf.Sin(e.phase) * swayAmplitude + e.drift) * e.depth * dt;

            if (e.localPos.y > halfH)
            {
                e.localPos.y = -halfH;
                e.localPos.x = Random.Range(-halfW, halfW);
            }
            else if (e.localPos.x < -halfW)
            {
                e.localPos.x += areaWidth;
            }
            else if (e.localPos.x > halfW)
            {
                e.localPos.x -= areaWidth;
            }

            float heightRatio = Mathf.InverseLerp(-halfH, halfH, e.localPos.y);
            float flicker = 0.7f + 0.3f * Mathf.Sin(e.phase * 2.2f);
            float alpha = e.baseColor.a * (1f - heightRatio * 0.7f) * flicker;
            e.renderer.color = new Color(e.baseColor.r, e.baseColor.g, e.baseColor.b, alpha);
            e.transform.localPosition = new Vector3(e.localPos.x, e.localPos.y, 0f);
            embers[i] = e;
        }
    }

    private void SyncToCamera()
    {
        if (cachedCamera == null)
        {
            cachedCamera = Camera.main;
        }

        if (cachedCamera != null)
        {
            Vector3 camPos = cachedCamera.transform.position;
            transform.position = new Vector3(camPos.x, camPos.y, 0f);
        }
    }

    private void OnDestroy()
    {
        if (pixelSprite != null)
        {
            Destroy(pixelSprite);
        }

        if (pixelTexture != null)
        {
            Destroy(pixelTexture);
        }
    }
}
