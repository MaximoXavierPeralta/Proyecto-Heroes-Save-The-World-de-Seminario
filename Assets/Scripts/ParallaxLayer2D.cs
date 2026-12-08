using UnityEngine;

public class ParallaxLayer2D : MonoBehaviour
{
    [SerializeField] private float parallaxFactor = 0.25f;
    [SerializeField] private float autoScrollSpeed;
    [SerializeField] private float tilePeriod;

    private Camera targetCamera;
    private Vector3 initialPosition;
    private float initialCameraX;
    private float scrollOffset;

    public void Configure(float factor, float autoScroll, float period)
    {
        parallaxFactor = factor;
        autoScrollSpeed = autoScroll;
        tilePeriod = period;
    }

    private void Start()
    {
        targetCamera = Camera.main;
        initialPosition = transform.position;
        initialCameraX = targetCamera != null ? targetCamera.transform.position.x : 0f;
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
            if (targetCamera == null)
            {
                return;
            }

            initialCameraX = targetCamera.transform.position.x;
        }

        scrollOffset += autoScrollSpeed * Time.deltaTime;
        float deltaCamX = targetCamera.transform.position.x - initialCameraX;

        float x;
        if (tilePeriod > 0f)
        {
            float relativeShift = -deltaCamX * parallaxFactor + scrollOffset;
            float wrapped = Mathf.Repeat(relativeShift + tilePeriod * 0.5f, tilePeriod) - tilePeriod * 0.5f;
            x = initialPosition.x + deltaCamX + wrapped;
        }
        else
        {
            x = initialPosition.x + deltaCamX * (1f - parallaxFactor) + scrollOffset;
        }

        transform.position = new Vector3(x, initialPosition.y, initialPosition.z);
    }
}
