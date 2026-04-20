using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

#if ENABLE_WINMD_SUPPORT
using HL2IRToolTracking;
using Windows.Perception.Spatial;
#endif

namespace IRToolTrack
{
    public class IRToolTracking : MonoBehaviour
    {
        public static IRToolTracking Instance { get; private set; }

        public IRToolController referenceTool; // Reference to the second tool (reference tool)
        public float updateInterval = 0.1f; // Update interval in seconds

#if ENABLE_WINMD_SUPPORT
        private HL2IRTracking toolTracking;
#endif
        private bool startToolTracking = false;
        private Dictionary<string, IRToolController> registeredTools = new Dictionary<string, IRToolController>();
        private Dictionary<string, float[]> transformBuffers = new Dictionary<string, float[]>();
        private float lastUpdateTime = 0f;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private async void Start()
        {
            await StartToolTrackingAsync();
        }

        public async Task StartToolTrackingAsync()
        {
            Debug.Log("Start Tracking");
#if ENABLE_WINMD_SUPPORT
            if (!startToolTracking && registeredTools.Count > 0)
            {
                await Task.Run(() =>
                {
                    if (toolTracking == null)
                    {
                        toolTracking = new HL2IRTracking();
                    }
                });

                UpdateReferenceWorldCoordinateSystem();
                toolTracking.RemoveAllToolDefinitions();

                foreach (var tool in registeredTools.Values)
                {
                    int min_visible_spheres = tool.sphere_count;
                    if (tool.max_occluded_spheres > 0 && (tool.sphere_count - tool.max_occluded_spheres) >= 3)
                    {
                        min_visible_spheres = tool.sphere_count - tool.max_occluded_spheres;
                    }
                    toolTracking.AddToolDefinition(
                        tool.sphere_count,
                        tool.sphere_positions,
                        tool.sphere_radius,
                        tool.identifier,
                        min_visible_spheres,
                        tool.lowpass_factor_rotation,
                        tool.lowpass_factor_position);

                    tool.StartTracking();
                }

                toolTracking.StartToolTracking();
                startToolTracking = true;
            }
#endif
        }

        public async Task StopToolTrackingAsync()
        {
            if (!startToolTracking)
            {
                Debug.Log("Tracking was not started, so cannot stop it");
                return;
            }

#if ENABLE_WINMD_SUPPORT
            if (toolTracking != null)
            {
                bool success = toolTracking.StopToolTracking();
                if (!success)
                {
                    Debug.Log("Could not stop tracking");
                }
            }
            startToolTracking = false;
            foreach (var tool in registeredTools.Values)
            {
                tool.StopTracking();
            }
#endif
            Debug.Log("Stopped Tracking");
        }

        public void UpdateReferenceWorldCoordinateSystem()
        {
#if ENABLE_WINMD_SUPPORT && UNITY_2021_2_OR_NEWER
            if (referenceTool != null)
            {
                Matrix4x4 matrix = referenceTool.transform.localToWorldMatrix;
                Vector3 position = matrix.GetColumn(3);
                Quaternion rotation = Quaternion.LookRotation(matrix.GetColumn(2), matrix.GetColumn(1));
                Pose pose = new Pose(position, rotation);

                SpatialCoordinateSystem referenceToolCoordinateSystem = Microsoft.MixedReality.OpenXR.PerceptionInterop.GetSceneCoordinateSystem(pose) as SpatialCoordinateSystem;
                toolTracking.SetReferenceCoordinateSystem(referenceToolCoordinateSystem);
                Debug.Log($"Updated reference coordinate system using {referenceTool.identifier}");
            }
            else
            {
                Debug.LogWarning("Reference tool is not set. Using default world origin.");
                SpatialCoordinateSystem unityWorldOrigin = Microsoft.MixedReality.OpenXR.PerceptionInterop.GetSceneCoordinateSystem(UnityEngine.Pose.identity) as SpatialCoordinateSystem;
                toolTracking.SetReferenceCoordinateSystem(unityWorldOrigin);
            }
#elif ENABLE_WINMD_SUPPORT && UNITY_2020_1_OR_NEWER
            IntPtr WorldOriginPtr = UnityEngine.XR.WindowsMR.WindowsMREnvironment.OriginSpatialCoordinateSystem;
            var unityWorldOrigin = System.Runtime.InteropServices.Marshal.GetObjectForIUnknown(WorldOriginPtr) as SpatialCoordinateSystem;
            toolTracking.SetReferenceCoordinateSystem(unityWorldOrigin);
#elif ENABLE_WINMD_SUPPORT
            IntPtr WorldOriginPtr = UnityEngine.XR.WSA.WorldManager.GetNativeISpatialCoordinateSystemPtr();
            var unityWorldOrigin = System.Runtime.InteropServices.Marshal.GetObjectForIUnknown(WorldOriginPtr) as SpatialCoordinateSystem;
            toolTracking.SetReferenceCoordinateSystem(unityWorldOrigin);
#endif
        }

        public void RegisterTool(IRToolController tool)
        {
            if (!registeredTools.ContainsKey(tool.identifier))
            {
                registeredTools.Add(tool.identifier, tool);
                Debug.Log($"Registered tool: {tool.identifier}");

                if (tool.isReferenceTool)
                {
                    SetReferenceTool(tool);
                }
            }
        }

        public void SetReferenceTool(IRToolController tool)
        {
            if (tool.isReferenceTool)
            {
                referenceTool = tool;
                Debug.Log($"Set {tool.identifier} as reference tool");
            }
            else
            {
                Debug.LogWarning($"{tool.identifier} is not marked as a reference tool");
            }
        }

        public void UnregisterTool(string toolIdentifier)
        {
            if (registeredTools.ContainsKey(toolIdentifier))
            {
                registeredTools.Remove(toolIdentifier);
                Debug.Log($"Unregistered tool: {toolIdentifier}");

                if (referenceTool != null && referenceTool.identifier == toolIdentifier)
                {
                    referenceTool = null;
                    Debug.Log("Reference tool unregistered. Setting reference tool to null.");
                }
            }
        }

        public float[] GetToolTransform(string toolIdentifier)
        {
#if ENABLE_WINMD_SUPPORT
            if (toolTracking != null && registeredTools.ContainsKey(toolIdentifier))
            {
                if (!transformBuffers.ContainsKey(toolIdentifier))
                {
                    transformBuffers[toolIdentifier] = new float[8];
                }
                float[] nativeTransform = toolTracking.GetToolTransform(toolIdentifier);
                Array.Copy(nativeTransform, transformBuffers[toolIdentifier], Math.Min(nativeTransform.Length, transformBuffers[toolIdentifier].Length));
                return transformBuffers[toolIdentifier];
            }
#endif
            return new float[8];
        }

        public long GetTimestamp()
        {
#if ENABLE_WINMD_SUPPORT
            return toolTracking != null ? toolTracking.GetTrackingTimestamp() : 0;
#else
            return 0;
#endif
        }

        private void Update()
        {
            if (startToolTracking && Time.time - lastUpdateTime >= updateInterval)
            {
                if (referenceTool == null)
                {
                    Debug.LogWarning("Reference tool is null in Update");
                }
                else
                {
                    Debug.Log($"Updating reference world coordinate system for {referenceTool.identifier}");
                }
                UpdateReferenceWorldCoordinateSystem();
                lastUpdateTime = Time.time;
            }
        }

        public async void ExitApplication()
        {
            await StopToolTrackingAsync();
            UnityEngine.Application.Quit();
        }
    }
}