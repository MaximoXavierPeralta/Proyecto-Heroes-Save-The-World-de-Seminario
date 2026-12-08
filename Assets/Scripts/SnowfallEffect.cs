using UnityEngine;

public class SnowfallEffect : MonoBehaviour
{
    [SerializeField] private Sprite[] snowflakeSprites = new Sprite[0];
    [SerializeField] private int maxFlakes = 180;
    [SerializeField] private float areaWidth = 24f;
    [SerializeField] private float areaHeight = 12f;
    [SerializeField] private float fallSpeed = 1.6f;
    [SerializeField] private float drift = 0.45f;
    [SerializeField] private float windSpeed = -0.35f;
    [SerializeField] private float swayAmplitude = 0.35f;
    [SerializeField] private float swayFrequency = 1.7f;
    [SerializeField] private float flakeSize = 0.7f;
    [SerializeField] private bool followMainCamera = true;
    [SerializeField] private int backSortingOrder = -5;
    [SerializeField] private int midSortingOrder = 4;
    [SerializeField] private int frontSortingOrder = 12;

    private struct Flake
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public Vector2 localPos;
        public float depth;
        public float speed;
        public float drift;
        public float phase;
    }

    private Flake[] flakes;
    private Camera cachedCamera;

    private void Start()
    {
        if (snowflakeSprites == null || snowflakeSprites.Length == 0)
        {
            Debug.LogWarning("SnowfallEffect: no hay sprites de copos asignados.", this);
            return;
        }

        cachedCamera = Camera.main;
        SyncToCamera();

        flakes = new Flake[maxFlakes];
        for (int i = 0; i < maxFlakes; i++)
        {
            GameObject flakeObj = new GameObject("Snowflake_" + i.ToString("000"));
            flakeObj.transform.SetParent(transform, false);

            SpriteRenderer sr = flakeObj.AddComponent<SpriteRenderer>();
            sr.sprite = snowflakeSprites[Random.Range(0, snowflakeSprites.Length)];

            int layer = i % 3;
            float depth;
            int sortOrder;
            if (layer == 0)
            {
                depth = Random.Range(0.35f, 0.55f);
                sortOrder = backSortingOrder;
            }
            else if (layer == 1)
            {
                depth = Random.Range(0.6f, 0.85f);
                sortOrder = midSortingOrder;
            }
            else
            {
                depth = Random.Range(0.9f, 1.2f);
                sortOrder = frontSortingOrder;
            }

            sr.sortingOrder = sortOrder;
            float alpha = Mathf.Clamp01(0.45f + 0.45f * depth);
            sr.color = new Color(1f, 1f, 1f, alpha);

            float scale = flakeSize * depth;
            flakeObj.transform.localScale = new Vector3(scale, scale, 1f);

            flakes[i] = new Flake
            {
                transform = flakeObj.transform,
                renderer = sr,
                depth = depth
            };

            ResetFlake(i, true);
        }
    }

    private void LateUpdate()
    {
        if (flakes == null)
        {
            return;
        }

        SyncToCamera();

        float dt = Time.deltaTime;
        float halfW = areaWidth * 0.5f;
        float halfH = areaHeight * 0.5f;

        for (int i = 0; i < flakes.Length; i++)
        {
            Flake f = flakes[i];
            f.phase += swayFrequency * dt;
            f.localPos.y -= f.speed * dt;
            f.localPos.x += (Mathf.Sin(f.phase) * swayAmplitude + f.drift + windSpeed) * f.depth * dt;

            if (f.localPos.y < -halfH)
            {
                f.localPos.y = halfH;
                f.localPos.x = Random.Range(-halfW, halfW);
            }
            else if (f.localPos.x < -halfW)
            {
                f.localPos.x += areaWidth;
            }
            else if (f.localPos.x > halfW)
            {
                f.localPos.x -= areaWidth;
            }

            f.transform.localPosition = new Vector3(f.localPos.x, f.localPos.y, 0f);
            flakes[i] = f;
        }
    }

    private void SyncToCamera()
    {
        if (!followMainCamera)
        {
            return;
        }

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

    private void ResetFlake(int index, bool randomY)
    {
        Flake f = flakes[index];
        float halfW = areaWidth * 0.5f;
        float halfH = areaHeight * 0.5f;

        f.localPos = new Vector2(
            Random.Range(-halfW, halfW),
            randomY ? Random.Range(-halfH, halfH) : halfH);
        f.speed = fallSpeed * Random.Range(0.75f, 1.35f) * f.depth;
        f.drift = drift * Random.Range(-0.8f, 0.8f);
        f.phase = Random.Range(0f, Mathf.PI * 2f);
        f.transform.localPosition = new Vector3(f.localPos.x, f.localPos.y, 0f);

        flakes[index] = f;
    }
}
