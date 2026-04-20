using UnityEngine;
using System.Collections.Generic;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace IRToolTrack
{
    public class NeedleTumorTracker : MonoBehaviour
    {
        [Header("References")]
        public Transform needleTip;
        public Transform referenceTool; // Reference to SecondTool transform

        [Header("Line Settings")]
        public float lineWidth = 0.001f;
        public Color lineColor = Color.green;

        [Header("Tumor Detection")]
        [Tooltip("Distance threshold to consider vertices as part of the same tumor")]
        public float clusterThreshold = 0.02f; // 2cm in Unity units
        [Tooltip("Minimum number of vertices to consider as a valid tumor")]
        public int minClusterSize = 10;

        // Added public property to expose the current distance
        public float CurrentDistance { get; private set; }

        private LineRenderer lineRenderer;
        private Vector3 nearestTumorPosition;
        private GameObject tumorCenterMarker;
        private bool tumorFound = false;
        private bool tumorsInitialized = false;

        // Store tumor centers in local space of the reference tool
        private List<Vector3> tumorCentersLocal = new List<Vector3>();
        private GameObject activeContainer = null;

        void Start()
        {
            InitializeLineRenderer();

            // Create a marker for the tumor center
            tumorCenterMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tumorCenterMarker.transform.localScale = new Vector3(0.005f, 0.005f, 0.005f);
            tumorCenterMarker.GetComponent<Renderer>().material.color = Color.red;
            tumorCenterMarker.SetActive(false);

            // Initially disable line
            lineRenderer.enabled = false;

            Debug.Log("NeedleTumorTracker initialized");
        }

        private void InitializeLineRenderer()
        {
            GameObject lineObject = new GameObject("NeedleTumorLine");
            lineObject.transform.SetParent(transform);
            lineRenderer = lineObject.AddComponent<LineRenderer>();

            // Set up line renderer properties for a solid line
            lineRenderer.startWidth = lineWidth;
            lineRenderer.endWidth = lineWidth;
            lineRenderer.positionCount = 2;

            // Create a material with solid color
            Material lineMaterial = new Material(Shader.Find("Sprites/Default"));
            lineMaterial.color = lineColor;
            lineRenderer.material = lineMaterial;
        }

        void Update()
        {
            // Check for valid references
            if (needleTip == null || referenceTool == null)
            {
                Debug.LogWarning("Needle Tip or Reference Tool reference is missing");
                return;
            }

            // Initialize tumor centers if not already done
            if (!tumorsInitialized)
            {
                InitializeTumorCenters();
            }

            // Find the nearest tumor
            if (tumorCentersLocal.Count > 0)
            {
                FindNearestTumorCenter();
                UpdateLine();
            }
            else if (lineRenderer.enabled)
            {
                // Hide line if no tumors found
                lineRenderer.enabled = false;
                tumorCenterMarker.SetActive(false);
            }
        }

        private void InitializeTumorCenters()
        {
            // Only try to initialize if we haven't already
            if (tumorsInitialized)
                return;

            // Find the required containers
            GameObject worldOriginContainer = GameObject.Find("WorldOriginContainer");
            if (worldOriginContainer == null)
            {
                Debug.LogWarning("WorldOriginContainer not found");
                return;
            }

            Transform rigidContainer = worldOriginContainer.transform.Find("ModelContainerRigid");
            Transform nonrigidContainer = worldOriginContainer.transform.Find("ModelContainerNonrigid");

            if (rigidContainer == null || nonrigidContainer == null)
            {
                Debug.LogWarning("Model containers not found under WorldOriginContainer");
                return;
            }

            // Determine which container is active
            if (rigidContainer.gameObject.activeInHierarchy)
            {
                activeContainer = rigidContainer.gameObject;
                Debug.Log("Using Rigid container for tumor tracking");
            }
            else if (nonrigidContainer.gameObject.activeInHierarchy)
            {
                activeContainer = nonrigidContainer.gameObject;
                Debug.Log("Using Nonrigid container for tumor tracking");
            }
            else
            {
                Debug.LogWarning("No active model container found");
                return;
            }

            // Initialize tumor centers list
            tumorCentersLocal.Clear();

            // Find all tumor models in the active container
            foreach (Transform child in activeContainer.transform)
            {
                if (child.name.Contains("Tumor"))
                {
                    MeshFilter meshFilter = child.GetComponentInChildren<MeshFilter>();
                    if (meshFilter != null && meshFilter.mesh != null)
                    {
                        // Find the tumor centers using clustering
                        FindTumorCentersInMesh(meshFilter);
                    }
                }
            }

            Debug.Log($"Initialized {tumorCentersLocal.Count} tumor centers");
            tumorsInitialized = true;
        }

        private void FindTumorCentersInMesh(MeshFilter meshFilter)
        {
            Mesh mesh = meshFilter.mesh;
            Vector3[] vertices = mesh.vertices;

            // Convert all vertices to world space
            Vector3[] worldVertices = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                worldVertices[i] = meshFilter.transform.TransformPoint(vertices[i]);
            }

            // Use a basic clustering approach to identify separate tumors
            bool[] processed = new bool[worldVertices.Length];

            for (int i = 0; i < worldVertices.Length; i++)
            {
                if (processed[i])
                    continue;

                // Start a new cluster
                List<Vector3> cluster = new List<Vector3>();
                Queue<int> queue = new Queue<int>();

                queue.Enqueue(i);
                processed[i] = true;

                // Process all connected vertices within threshold distance
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    cluster.Add(worldVertices[current]);

                    // Check neighbors
                    for (int j = 0; j < worldVertices.Length; j++)
                    {
                        if (!processed[j] && Vector3.Distance(worldVertices[current], worldVertices[j]) < clusterThreshold)
                        {
                            queue.Enqueue(j);
                            processed[j] = true;
                        }
                    }
                }

                // If cluster is large enough, calculate its center
                if (cluster.Count >= minClusterSize)
                {
                    Vector3 worldCenter = Vector3.zero;
                    foreach (Vector3 vertex in cluster)
                    {
                        worldCenter += vertex;
                    }
                    worldCenter /= cluster.Count;

                    // Convert world center to local space relative to the reference tool
                    Vector3 localCenter = referenceTool.InverseTransformPoint(worldCenter);
                    tumorCentersLocal.Add(localCenter);

                    Debug.Log($"Found tumor center: World pos={worldCenter}, Local pos={localCenter}, cluster size: {cluster.Count}");
                }
            }
        }

        void FindNearestTumorCenter()
        {
            float minDistance = float.MaxValue;
            Vector3 nearestLocalCenter = Vector3.zero;

            // Convert needle tip to reference tool's local space
            Vector3 needleTipLocal = referenceTool.InverseTransformPoint(needleTip.position);

            foreach (Vector3 localCenter in tumorCentersLocal)
            {
                // Calculate distance in local space
                float distance = Vector3.Distance(needleTipLocal, localCenter);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    nearestLocalCenter = localCenter;
                }
            }

            // Store the distance value
            CurrentDistance = minDistance;

            // Convert nearest tumor center back to world space
            nearestTumorPosition = referenceTool.TransformPoint(nearestLocalCenter);

            // Update the tumor center marker
            tumorCenterMarker.transform.position = nearestTumorPosition;
            tumorCenterMarker.SetActive(true);
            tumorFound = true;
        }

        void UpdateLine()
        {
            if (!tumorFound || needleTip == null)
                return;

            Vector3 startPoint = needleTip.position;
            Vector3 endPoint = nearestTumorPosition;

            // Update line renderer
            lineRenderer.SetPosition(0, startPoint);
            lineRenderer.SetPosition(1, endPoint);

            // Enable line
            lineRenderer.enabled = true;
        }

        // Call this method when switching between rigid and non-rigid models
        public void ResetTumorCenters()
        {
            tumorsInitialized = false;
            tumorCentersLocal.Clear();
        }
    }
}