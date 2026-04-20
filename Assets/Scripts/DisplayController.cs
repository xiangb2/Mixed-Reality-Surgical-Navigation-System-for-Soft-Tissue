using UnityEngine;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.MixedReality.Toolkit.UI;
using Microsoft.MixedReality.Toolkit.Utilities;
using Microsoft.MixedReality.Toolkit.Input;
using System.Diagnostics;
using Debug = UnityEngine.Debug;
#if WINDOWS_UWP
using Windows.Networking.Sockets;
using Windows.Storage.Streams;
using Windows.Storage;
#endif

public class DisplayController : MonoBehaviour
{
    [SerializeField] string hostIPAddress = "10.252.4.105";
    [SerializeField] string port = "9090";
    [SerializeField] float reconnectInterval = 5f;
    public Renderer ConnectionStatusLED;
    public Transform secondToolTransform; // Reference to the SecondTool's transform

    private bool connected = false;
    public bool Connected { get { return connected; } }
    private GameObject modelContainerNonrigid;
    private GameObject modelContainerRigid;
    private GameObject worldOriginContainer; // Container for all models

    private List<Color> modelColors = new List<Color>
    {
        Color.blue,
        Color.red,
        Color.yellow,
    };

    private Matrix4x4 transformationMatrix;

#if WINDOWS_UWP
    StreamSocket socket = null;
    DataWriter dw;
    DataReader dr;
#endif

    private void Start()
    {
        InitializeContainers();

#if WINDOWS_UWP
        ConnectToServer();
#endif
    }

    private void InitializeContainers()
    {
        worldOriginContainer = new GameObject("WorldOriginContainer");
        modelContainerNonrigid = new GameObject("ModelContainerNonrigid");
        modelContainerRigid = new GameObject("ModelContainerRigid");

        modelContainerNonrigid.transform.SetParent(worldOriginContainer.transform, false);
        modelContainerRigid.transform.SetParent(worldOriginContainer.transform, false);
    }

    private void Update()
    {
        UpdateWorldOrigin();
    }

    private void UpdateWorldOrigin()
    {
        if (secondToolTransform != null)
        {
            // Update the position and rotation of the world origin container
            worldOriginContainer.transform.SetPositionAndRotation(secondToolTransform.position, secondToolTransform.rotation);
            Debug.Log($"Updated world origin to position: {secondToolTransform.position}, rotation: {secondToolTransform.rotation}");
        }
        else
        {
            Debug.LogWarning("SecondTool transform is not set. World origin is not being updated.");
        }
    }

    // Public methods to control visibility
    // Only modifying the relevant methods in DisplayController.cs

    // Public methods to control visibility
    public void ShowNonrigidModels()
    {
        SetModelGroupVisibility(modelContainerNonrigid, true);
        SetModelGroupVisibility(modelContainerRigid, false);
        Debug.Log("Showing Nonrigid models");

        // Reset tumor centers for tracking
        ResetNeedleTumorTracker();
    }

    public void ShowRigidModels()
    {
        SetModelGroupVisibility(modelContainerNonrigid, false);
        SetModelGroupVisibility(modelContainerRigid, true);
        Debug.Log("Showing Rigid models");

        // Reset tumor centers for tracking
        ResetNeedleTumorTracker();
    }

    private void SetModelGroupVisibility(GameObject container, bool isVisible)
    {
        if (container != null)
        {
            container.SetActive(isVisible);
            Debug.Log($"Set {container.name} visibility to {isVisible}");
        }
        else
        {
            Debug.LogWarning($"Attempted to set visibility on null container");
        }
    }

    // New method to reset the tumor tracker
    private void ResetNeedleTumorTracker()
    {
        // Find the NeedleTumorTracker component in the scene
        IRToolTrack.NeedleTumorTracker tracker = FindObjectOfType<IRToolTrack.NeedleTumorTracker>();

        if (tracker != null)
        {
            tracker.ResetTumorCenters();
            Debug.Log("Reset tumor centers after model visibility change");
        }
        else
        {
            Debug.LogWarning("NeedleTumorTracker not found in scene");
        }
    }

#if WINDOWS_UWP
    private async void ConnectToServer()
    {
        while (!connected)
        {
            try
            {
                Debug.Log($"Attempting to connect to {hostIPAddress}:{port}");
                socket = new StreamSocket();
                var hostName = new Windows.Networking.HostName(hostIPAddress);
                await socket.ConnectAsync(hostName, port);
                dw = new DataWriter(socket.OutputStream);
                dr = new DataReader(socket.InputStream);
                dr.InputStreamOptions = InputStreamOptions.Partial;
                connected = true;
                ConnectionStatusLED.material.color = Color.green;
                Debug.Log("Connected to server");
                ListenForData();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to connect: {ex.Message}");
                await Task.Delay(TimeSpan.FromSeconds(reconnectInterval));
            }
        }
    }

    private async void ListenForData()
    {
        while (connected)
        {
            try
            {
                uint headerSize = await dr.LoadAsync(4);
                if (headerSize == 4)
                {
                    string header = dr.ReadString(4);
                    if (header == "BTCH")
                    {
                        await ReceiveModelBatch();
                    }
                    else if (header == "KEEP")
                    {
                        Debug.Log("Received keep-alive packet");
                    }
                    else
                    {
                        Debug.LogWarning($"Received unknown header: {header}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error receiving data: {ex.Message}");
                break;
            }
        }
        connected = false;
        ConnectionStatusLED.material.color = Color.red;
        socket?.Dispose();
        socket = null;
        Debug.Log("Disconnected from server. Attempting to reconnect...");
        ConnectToServer();
    }

    private async Task ReceiveModelBatch()
    {
        try
        {
            Debug.Log("Starting to receive model batch");
            uint fileCount = await dr.LoadAsync(sizeof(int));
            int count = dr.ReadInt32();
            Debug.Log($"Receiving {count} files");

            List<string> filePaths = new List<string>();

            for (int i = 0; i < count; i++)
            {
                uint fileNameLength = await dr.LoadAsync(sizeof(int));
                int nameLength = dr.ReadInt32();
                uint stringData = await dr.LoadAsync((uint)nameLength);
                string fileName = dr.ReadString((uint)nameLength);

                uint fileSize = await dr.LoadAsync(sizeof(int));
                int size = dr.ReadInt32();
                Debug.Log($"Receiving file: {fileName}, size: {size} bytes");

                byte[] fileData = new byte[size];
                int bytesRead = 0;
                while (bytesRead < size)
                {
                    uint chunk = await dr.LoadAsync((uint)Math.Min(8192, size - bytesRead));
                    byte[] buffer = new byte[chunk];
                    dr.ReadBytes(buffer);
                    System.Buffer.BlockCopy(buffer, 0, fileData, bytesRead, (int)chunk);
                    bytesRead += (int)chunk;
                }

                string localPath = await SaveFileLocally(fileName, fileData);
                filePaths.Add(localPath);
                Debug.Log($"File saved locally at {localPath}");

                // If it's the transform file, read the matrix
                if (fileName.EndsWith(".xform"))
                {
                    transformationMatrix = ReadTransformationMatrix(localPath);
                }
            }

            Debug.Log("All files received. Starting to load and display models.");
            StartCoroutine(LoadAndDisplayModelBatchCoroutine(filePaths));
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error in ReceiveModelBatch: {ex.Message}");
            Debug.LogException(ex);
        }
    }

    private async Task<string> SaveFileLocally(string fileName, byte[] fileData)
    {
        StorageFolder localFolder = ApplicationData.Current.LocalFolder;
        StorageFile file = await localFolder.CreateFileAsync(fileName, CreationCollisionOption.ReplaceExisting);
        await FileIO.WriteBytesAsync(file, fileData);
        return file.Path;
    }
#endif

    private IEnumerator LoadAndDisplayModelBatchCoroutine(List<string> filePaths)
    {
        Debug.Log($"LoadAndDisplayModelBatchCoroutine started for {filePaths.Count} files");

        if (modelContainerNonrigid != null)
        {
            foreach (Transform child in modelContainerNonrigid.transform)
            {
                Destroy(child.gameObject);
            }
        }
        if (modelContainerRigid != null)
        {
            foreach (Transform child in modelContainerRigid.transform)
            {
                Destroy(child.gameObject);
            }
        }

        List<GameObject> loadedModelsNonrigid = new List<GameObject>();
        List<GameObject> loadedModelsRigid = new List<GameObject>();

        int modelIndex = 0;

        for (int fileIndex = 0; fileIndex < filePaths.Count; fileIndex++)
        {
            string filePath = filePaths[fileIndex];
            if (!File.Exists(filePath) || !filePath.EndsWith(".obj"))
            {
                continue;
            }

            GameObject modelWrapper = new GameObject(Path.GetFileNameWithoutExtension(filePath));

            // Determine which container to use based on the file name
            if (Path.GetFileName(filePath).Contains("Deformed"))
            {
                modelWrapper.transform.SetParent(modelContainerNonrigid.transform, false);
                loadedModelsNonrigid.Add(modelWrapper);
                Debug.Log($"Added {modelWrapper.name} to Nonrigid container");
            }
            else
            {
                modelWrapper.transform.SetParent(modelContainerRigid.transform, false);
                loadedModelsRigid.Add(modelWrapper);
                Debug.Log($"Added {modelWrapper.name} to Rigid container");
            }

            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();

            using (StreamReader reader = new StreamReader(filePath))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string[] parts = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 0)
                    {
                        if (parts[0] == "v")
                        {
                            Vector3 vertex = new Vector3(
                            float.Parse(parts[1], CultureInfo.InvariantCulture),
                            float.Parse(parts[2], CultureInfo.InvariantCulture),
                            float.Parse(parts[3], CultureInfo.InvariantCulture));

                            // Apply transformation matrix
                            vertex = transformationMatrix.MultiplyPoint3x4(vertex);

                            // Convert to meters (assuming input is in millimeters)
                            vertex *= 0.001f;

                            vertices.Add(vertex);
                        }
                        else if (parts[0] == "f")
                        {
                            for (int i = 1; i < parts.Length - 1; i++)
                            {
                                int v1 = int.Parse(parts[1].Split('/')[0]) - 1;
                                int v2 = int.Parse(parts[i].Split('/')[0]) - 1;
                                int v3 = int.Parse(parts[i + 1].Split('/')[0]) - 1;
                                triangles.Add(v1);
                                triangles.Add(v2);
                                triangles.Add(v3);
                            }
                        }
                    }
                }
            }

            Mesh mesh = new Mesh();
            mesh.vertices = vertices.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();

            GameObject model = new GameObject("Model");
            model.transform.SetParent(modelWrapper.transform, false);
            MeshFilter meshFilter = model.AddComponent<MeshFilter>();
            meshFilter.mesh = mesh;
            MeshRenderer meshRenderer = model.AddComponent<MeshRenderer>();

            Material modelMaterial = new Material(Shader.Find("Standard"));
            Color assignedColor = modelColors[modelIndex % modelColors.Count];
            modelMaterial.color = assignedColor;
            meshRenderer.material = modelMaterial;

            Debug.Log($"Model {modelIndex} (File: {Path.GetFileName(filePath)}) assigned color: {assignedColor}");

            Debug.Log($"3D Model loaded: {filePath}");

            modelIndex++;
            yield return null;
        }

        // Initially hide both groups
        SetModelGroupVisibility(modelContainerNonrigid, false);
        SetModelGroupVisibility(modelContainerRigid, false);

        Debug.Log("Finished loading and displaying all models");

        foreach (string filePath in filePaths)
        {
            yield return StartCoroutine(DeleteFileCoroutine(filePath));
        }
    }

    private Matrix4x4 ReadTransformationMatrix(string filePath)
    {
        Matrix4x4 matrix = Matrix4x4.identity;
        string[] lines = File.ReadAllLines(filePath);
        for (int i = 0; i < 4; i++)
        {
            string[] values = lines[i].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int j = 0; j < 4; j++)
            {
                float value = float.Parse(values[j], CultureInfo.InvariantCulture);
                matrix[i, j] = value;
            }
        }

        Debug.Log("Received Transformation Matrix:");
        DebugLogMatrix(matrix);

        return matrix;
    }

    private void DebugLogMatrix(Matrix4x4 matrix)
    {
        string matrixString = "";
        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                matrixString += matrix[i, j].ToString("F6") + " ";
            }
            matrixString += "\n";
        }
        Debug.Log(matrixString);
    }

    private IEnumerator DeleteFileCoroutine(string filePath)
    {
        bool deleted = false;
        Exception deleteException = null;

        Task.Run(async () =>
        {
            try
            {
#if WINDOWS_UWP
                StorageFile file = await StorageFile.GetFileFromPathAsync(filePath);
                await file.DeleteAsync();
#else
                File.Delete(filePath);
#endif
                deleted = true;
            }
            catch (Exception e)
            {
                deleteException = e;
            }
        });

        while (!deleted && deleteException == null)
        {
            yield return null;
        }

        if (deleted)
        {
            Debug.Log($"Temporary file deleted: {filePath}");
        }
        else if (deleteException != null)
        {
            Debug.LogError($"Failed to delete temporary file: {deleteException.Message}");
        }
    }

    private void OnApplicationQuit()
    {
#if WINDOWS_UWP
        socket?.Dispose();
#endif
    }
}