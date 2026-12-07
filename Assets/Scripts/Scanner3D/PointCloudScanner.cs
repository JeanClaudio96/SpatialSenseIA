using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace SpatialSense.Scanner3D
{
    public sealed class PointCloudScanner : MonoBehaviour
    {
        [SerializeField] private Camera arCamera;
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private ARPointCloudManager pointCloudManager;
        [SerializeField] private ARCameraBackground cameraBackground;
        [SerializeField, Range(1, 48)] private int raysPerBatch = 16;
        [SerializeField, Range(5f, 60f)] private float coneAngle = 30f;
        [SerializeField, Min(0.5f)] private float maxDistance = 7f;
        [SerializeField, Min(0.01f)] private float sampleInterval = 0.08f;
        [SerializeField, Min(0.005f)] private float voxelSize = 0.025f;
        [SerializeField, Range(1000, 50000)] private int maxPoints = 30000;
        [SerializeField, Min(0.003f)] private float pointSize = 0.018f;

        private readonly List<ARRaycastHit> hits = new List<ARRaycastHit>(8);
        private readonly List<Vector3> positions = new List<Vector3>(8192);
        private readonly HashSet<Vector3Int> cells = new HashSet<Vector3Int>();
        private ParticleSystem rendererSystem;
        private ParticleSystem.Particle[] particleBuffer;
        private float timer;
        private bool scanning;
        private string status = "Inicializando ARCore";
        private string exportedPath = "";

        public int PointCount => positions.Count;
        public string Status => status;

        private void Awake()
        {
            if (arCamera == null) arCamera = Camera.main;
            if (raycastManager == null) raycastManager = FindObjectOfType<ARRaycastManager>();
            if (pointCloudManager == null) pointCloudManager = FindObjectOfType<ARPointCloudManager>();
            if (cameraBackground == null) cameraBackground = FindObjectOfType<ARCameraBackground>();

            if (arCamera != null)
            {
                arCamera.clearFlags = CameraClearFlags.SolidColor;
                arCamera.backgroundColor = Color.black;
            }
            if (cameraBackground != null) cameraBackground.enabled = false;

            GameObject renderObject = new GameObject("SpatialSense Point Renderer");
            renderObject.transform.SetParent(transform, false);
            rendererSystem = renderObject.AddComponent<ParticleSystem>();
            var main = rendererSystem.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxPoints;
            main.startSize = pointSize;
            main.startLifetime = Mathf.Infinity;
            var emission = rendererSystem.emission;
            emission.enabled = false;
            particleBuffer = new ParticleSystem.Particle[maxPoints];
            rendererSystem.Play();
        }

        private void Update()
        {
            if (arCamera == null) return;
            if (ARSession.state != ARSessionState.SessionTracking)
            {
                status = "AR: " + ARSession.state;
                return;
            }

            status = scanning ? "Varredura ativa" : "Tracking ativo";
            if (!scanning) return;

            timer += Time.deltaTime;
            if (timer < sampleInterval) return;
            timer = 0f;

            CollectFeaturePoints();
            for (int i = 0; i < raysPerBatch; i++) CastRay();
        }

        public void StartScan() { scanning = true; status = "Varredura ativa"; }
        public void StopScan() { scanning = false; status = "Varredura pausada"; }

        public void ClearScan()
        {
            scanning = false;
            positions.Clear();
            cells.Clear();
            if (rendererSystem != null) rendererSystem.Clear();
            status = "Nuvem limpa";
        }

        private void CollectFeaturePoints()
        {
            if (pointCloudManager == null) return;
            foreach (ARPointCloud cloud in pointCloudManager.trackables)
            {
                if (!cloud.positions.HasValue) continue;
                var values = cloud.positions.Value;
                for (int i = 0; i < values.Length; i++)
                    AddPoint(cloud.transform.TransformPoint(values[i]));
            }
        }

        private void CastRay()
        {
            if (raycastManager == null) return;
            Vector2 jitter = UnityEngine.Random.insideUnitCircle;
            float spread = Mathf.Tan(coneAngle * Mathf.Deg2Rad);
            Vector3 dir = (arCamera.transform.forward
                + arCamera.transform.right * jitter.x * spread
                + arCamera.transform.up * jitter.y * spread).normalized;

            Vector3 destination = arCamera.transform.position + dir * maxDistance;
            Vector2 screen = arCamera.WorldToScreenPoint(destination);
            hits.Clear();

            if (!raycastManager.Raycast(screen, hits,
                TrackableType.PlaneWithinPolygon | TrackableType.FeaturePoint))
                return;

            for (int i = 0; i < hits.Count; i++)
                if (Vector3.Distance(arCamera.transform.position, hits[i].pose.position) <= maxDistance)
                    AddPoint(hits[i].pose.position);
        }

        private void AddPoint(Vector3 world)
        {
            if (positions.Count >= maxPoints) return;
            Vector3Int key = new Vector3Int(
                Mathf.RoundToInt(world.x / voxelSize),
                Mathf.RoundToInt(world.y / voxelSize),
                Mathf.RoundToInt(world.z / voxelSize));
            if (!cells.Add(key)) return;

            positions.Add(world);
            float d = Vector3.Distance(arCamera.transform.position, world);
            Color32 color = d < 1f ? new Color32(255, 35, 35, 255)
                : d < 2.5f ? new Color32(255, 225, 0, 255)
                : d < 5f ? new Color32(0, 225, 240, 255)
                : new Color32(20, 48, 130, 255);

            int index = positions.Count - 1;
            particleBuffer[index] = new ParticleSystem.Particle
            {
                position = world,
                startColor = color,
                startSize = pointSize,
                startLifetime = Mathf.Infinity,
                remainingLifetime = Mathf.Infinity
            };
            rendererSystem.SetParticles(particleBuffer, positions.Count);
        }

        public string ExportPly()
        {
            if (positions.Count == 0) { status = "Nenhum ponto coletado"; return ""; }
            string path = Path.Combine(Application.persistentDataPath,
                "SpatialSense_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".ply");
            StringBuilder text = new StringBuilder(positions.Count * 48);
            text.AppendLine("ply");
            text.AppendLine("format ascii 1.0");
            text.AppendLine("element vertex " + positions.Count.ToString(CultureInfo.InvariantCulture));
            text.AppendLine("property float x");
            text.AppendLine("property float y");
            text.AppendLine("property float z");
            text.AppendLine("property uchar red");
            text.AppendLine("property uchar green");
            text.AppendLine("property uchar blue");
            text.AppendLine("end_header");

            for (int i = 0; i < positions.Count; i++)
            {
                Vector3 p = positions[i];
                float d = Vector3.Distance(arCamera.transform.position, p);
                Color32 c = d < 1f ? new Color32(255,35,35,255)
                    : d < 2.5f ? new Color32(255,225,0,255)
                    : d < 5f ? new Color32(0,225,240,255)
                    : new Color32(20,48,130,255);
                text.Append(p.x.ToString("F5", CultureInfo.InvariantCulture)).Append(' ')
                    .Append(p.y.ToString("F5", CultureInfo.InvariantCulture)).Append(' ')
                    .Append(p.z.ToString("F5", CultureInfo.InvariantCulture)).Append(' ')
                    .Append(c.r).Append(' ').Append(c.g).Append(' ').Append(c.b).AppendLine();
            }
            File.WriteAllText(path, text.ToString(), Encoding.UTF8);
            exportedPath = path;
            status = "PLY salvo no armazenamento do aplicativo";
            Debug.Log("SpatialSense PLY: " + path);
            return path;
        }

        public string ExportedPath => exportedPath;
    }
}
