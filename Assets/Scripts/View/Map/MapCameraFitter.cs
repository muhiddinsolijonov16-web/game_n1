using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Qiya (2.5D) kamerani xaritaga moslaydi: xarita to'liq ko'rinadi, tepa va pastda UI uchun joy qoladi.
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

        [Header("Kattalashtirish")]
        [SerializeField] private float maxZoom = 2.5f;

        private Camera cam;
        private Vector3 basePosition;  // butun xarita ko'rinadigan joy
        private float baseDistance;
        private float zoom = 1f;
        private Vector3 pan;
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

        /// <summary>Kameraning qiyalik burchagi (gradus). Katta bo'lsa 2.5D kuchliroq.</summary>
        public const float TiltAngle = 35f;

        /// <summary>Yerda "turgan" rasmlar (baza, daraxt, askar) uchun burilish.</summary>
        public static readonly Quaternion Billboard = Quaternion.Euler(-TiltAngle, 0f, 0f);

        private const float FieldOfView = 28f;

        public void Fit()
        {
            if (cam == null)
            {
                cam = GetComponent<Camera>();
            }

            if (cam == null || cam.aspect <= 0.0001f)
            {
                return;
            }

            cam.orthographic = false;
            cam.fieldOfView = FieldOfView;
            transform.rotation = Billboard;

            // ekranda xarita egallaydigan qism: tepada UI panel uchun joy qoladi
            float total = mapHeight + paddingTop + paddingBottom;
            float low = Mathf.Max(0.02f, paddingBottom / total * 0.3f);
            float high = 1f - Mathf.Max(0.13f, paddingTop / total);

            float halfW = mapWidth * 0.5f + paddingSide + 0.4f;
            float halfH = mapHeight * 0.5f + 0.5f;
            Vector3 target = new Vector3(mapCenter.x, mapCenter.y, 0f);
            float distance = 40f;
            float tan = Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);

            // bir necha qadamda masofa va markazni moslaymiz
            for (int step = 0; step < 30; step++)
            {
                transform.position = target - transform.forward * distance;

                Vector2 min = Vector2.one * float.MaxValue;
                Vector2 max = Vector2.one * float.MinValue;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 corner = new Vector3(
                        mapCenter.x + (i % 2 == 0 ? -halfW : halfW),
                        mapCenter.y + (i < 2 ? -halfH : halfH),
                        0f);
                    Vector3 view = cam.WorldToViewportPoint(corner);
                    min = Vector2.Min(min, view);
                    max = Vector2.Max(max, view);
                }

                float shift = (min.y + max.y) * 0.5f - (low + high) * 0.5f;
                target.y += shift * 2f * distance * tan / Mathf.Cos(TiltAngle * Mathf.Deg2Rad);
                distance *= Mathf.Max(max.x - min.x, (max.y - min.y) / (high - low));
            }

            basePosition = target - transform.forward * distance;
            baseDistance = distance;
            lastAspect = cam.aspect;
            ResetZoom();
        }

        public bool IsZoomed { get { return zoom > 1.001f; } }

        public void ResetZoom()
        {
            zoom = 1f;
            pan = Vector3.zero;
            if (baseDistance > 0f) transform.position = basePosition;
        }

        /// <summary>
        /// Ekrandagi 'from' nuqtasi ostidagi yer 'to' nuqtasiga kelguncha suradi va 'factor' marta kattalashtiradi.
        /// </summary>
        public void ZoomAndPan(Vector2 from, Vector2 to, float factor)
        {
            if (cam == null || baseDistance <= 0f) return;

            Vector3 before = GroundPoint(from);
            zoom = Mathf.Clamp(zoom * factor, 1f, Mathf.Max(1f, maxZoom));
            Apply();
            pan += before - GroundPoint(to);

            // xaritadan chiqib ketmasin: zoom 1 bo'lsa, surilmaydi
            float k = 1f - 1f / zoom;
            float limitX = (mapWidth * 0.5f + paddingSide) * k;
            float limitY = (mapHeight * 0.5f + paddingSide) * k;
            pan.x = Mathf.Clamp(pan.x, -limitX, limitX);
            pan.y = Mathf.Clamp(pan.y, -limitY, limitY);
            pan.z = 0f;
            Apply();
        }

        private void Apply()
        {
            transform.position = basePosition + transform.forward * (baseDistance * (1f - 1f / zoom)) + pan;
        }

        private Vector3 GroundPoint(Vector2 screen)
        {
            Ray ray = cam.ScreenPointToRay(screen);
            return ray.GetPoint(-ray.origin.z / ray.direction.z);
        }
    }
}