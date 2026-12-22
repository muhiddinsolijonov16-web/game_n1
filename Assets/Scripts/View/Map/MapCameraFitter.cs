using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Ortografik kamerani xaritaga moslaydi: xarita to'liq ko'rinadi, tepa va pastda UI uchun joy qoladi.
    /// Ekran nisbati (aspect) o'zgarsa, o'zi qayta moslanadi.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MapCameraFitter : MonoBehaviour
    {
        [Header("Xarita")]
        [SerializeField] private float mapWidth = 9f;
        [SerializeField] private float mapHeight = 16f;
        [SerializeField] private Vector2 mapCenter = Vector2.zero;

        [Header("Bo'sh joy (xarita birligida)")]
        [Tooltip("Tepada UI uchun (ism, taymer).")]
        [SerializeField] private float paddingTop = 1.8f;
        [Tooltip("Pastda UI uchun (Askar chiqar tugmasi, qoidalar chizig'i).")]
        [SerializeField] private float paddingBottom = 2.0f;
        [SerializeField] private float paddingSide = 0.3f;

        [Header("Kamera")]
        [SerializeField] private float cameraZ = -10f;

        private Camera cam;
        private float lastAspect = -1f;

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            Fit();
        }

        private void LateUpdate()
        {
            if (cam == null)
            {
                cam = GetComponent<Camera>();
                if (cam == null)
                {
                    return;
                }
            }

            if (!Mathf.Approximately(cam.aspect, lastAspect))
            {
                Fit();
            }
        }

        /// <summary>Xarita o'lchami o'zgarganda chaqiriladi.</summary>
        public void SetMapSize(float width, float height)
        {
            mapWidth = Mathf.Max(0.1f, width);
            mapHeight = Mathf.Max(0.1f, height);
            Fit();
        }

        public void Fit()
        {
            if (cam == null)
            {
                cam = GetComponent<Camera>();
            }

            if (cam == null)
            {
                return;
            }

            float aspect = cam.aspect;
            if (aspect <= 0.0001f)
            {
                return;
            }

            float totalHeight = mapHeight + paddingTop + paddingBottom;
            float totalWidth = mapWidth + paddingSide * 2f;

            float sizeByHeight = totalHeight * 0.5f;
            float sizeByWidth = totalWidth / (2f * aspect);

            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(sizeByHeight, sizeByWidth);

            // yuqorida ko'proq joy bo'lsa, kamera xaritaga nisbatan yuqoriga siljiydi
            float centerY = mapCenter.y + (paddingTop - paddingBottom) * 0.5f;
            transform.position = new Vector3(mapCenter.x, centerY, cameraZ);

            lastAspect = aspect;
        }
    }
}
