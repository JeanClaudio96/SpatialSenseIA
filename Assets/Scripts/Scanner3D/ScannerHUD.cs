using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace SpatialSense.Scanner3D
{
    public sealed class ScannerHUD : MonoBehaviour
    {
        private PointCloudScanner scanner;
        private GUIStyle heading, info, button;

        private void Awake() { scanner = FindObjectOfType<PointCloudScanner>(); }

        private void OnGUI()
        {
            if (heading == null)
            {
                heading = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
                heading.normal.textColor = new Color(0.15f, 0.85f, 1f);
                info = new GUIStyle(GUI.skin.label) { fontSize = 14 };
                info.normal.textColor = Color.white;
                button = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };
            }

            float scale = Mathf.Clamp(Screen.width / 420f, 0.85f, 1.4f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUI.Label(new Rect(16, 16, 390, 32), "SPATIALSENSE / 3D SCANNER", heading);
            GUI.Label(new Rect(16, 54, 390, 24), "AR: " + ARSession.state, info);
            GUI.Label(new Rect(16, 80, 390, 24),
                "Pontos: " + (scanner != null ? scanner.PointCount : 0), info);
            GUI.Label(new Rect(16, 106, 390, 24),
                scanner != null ? scanner.Status : "Aguardando scanner", info);

            float w = (Screen.width / scale - 44f) / 3f;
            float y = Screen.height / scale - 72f;
            if (GUI.Button(new Rect(12, y, w, 52), "INICIAR", button)) scanner?.StartScan();
            if (GUI.Button(new Rect(22 + w, y, w, 52), "PARAR", button)) scanner?.StopScan();
            if (GUI.Button(new Rect(32 + 2 * w, y, w, 52), "EXPORTAR", button)) scanner?.ExportPly();

            GUI.matrix = previous;
        }
    }
}
