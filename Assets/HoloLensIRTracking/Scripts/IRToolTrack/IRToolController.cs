using UnityEngine;
using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace IRToolTrack
{
    public class IRToolController : MonoBehaviour
    {
        public string identifier;
        public GameObject[] spheres;
        public bool isReferenceTool = false;
        public bool disableUntilDetection = false;
        public bool disableWhenTrackingLost = false;
        public float secondsLostUntilDisable = 3;
        public float sphere_radius = 5.8f;
        public int max_occluded_spheres = 0;
        public float lowpass_factor_rotation = 0.1f;
        public float lowpass_factor_position = 0.1f;

        public Transform stylus_tip;
        public IRToolController otherTool;

        private bool childrenActive = true;
        private long lastUpdate = 0;
        private float lastSpotted = 0;
        private Vector3 targetPosition = Vector3.zero;
        private Quaternion targetRotation = Quaternion.identity;
        private bool[] childAtIndexActive;
        private float[] cachedSpherePositions;
        private float[] toolTransform = new float[8];

        private bool isRecording = false;
        private UdpClient udpClient;
        private string serverIP = "10.252.4.105"; // PC
        private int serverPort = 9091;

        public int sphere_count => spheres.Length;
        public float[] sphere_positions => cachedSpherePositions;

        private void Start()
        {
            childAtIndexActive = new bool[transform.childCount];
            UpdateCachedSpherePositions();

            if (IRToolTracking.Instance != null)
            {
                IRToolTracking.Instance.RegisterTool(this);
                Debug.Log($"Registered tool: {identifier}, IsReferenceTool: {isReferenceTool}");
            }
            else
            {
                Debug.LogError("IRToolTracking.Instance is null. Make sure it's initialized before this script.");
            }

            if (!isReferenceTool)
            {
                udpClient = new UdpClient();
            }

#if !UNITY_EDITOR
            if (disableUntilDetection)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    var curChild = transform.GetChild(i).gameObject;
                    if (curChild.activeSelf)
                    {
                        childAtIndexActive[i] = true;
                        curChild.SetActive(false);
                    }
                }
                childrenActive = false;
            }
#endif
        }

        private void OnDestroy()
        {
            if (IRToolTracking.Instance != null)
            {
                IRToolTracking.Instance.UnregisterTool(identifier);
            }
            if (udpClient != null)
            {
                udpClient.Close();
            }
        }

        private void UpdateCachedSpherePositions()
        {
            cachedSpherePositions = new float[sphere_count * 3];
            for (int i = 0; i < sphere_count; i++)
            {
                Vector3 pos = spheres[i].transform.localPosition;
                int index = i * 3;
                cachedSpherePositions[index] = pos.x;
                cachedSpherePositions[index + 1] = pos.y;
                cachedSpherePositions[index + 2] = pos.z;
            }
        }

        public enum Status
        {
            Inactive,
            Active
        }
        private Status _subStatus = Status.Inactive;

        public void StartTracking()
        {
            if (_subStatus == Status.Active)
            {
                Debug.Log($"Tool tracking already started for {identifier}.");
                return;
            }
            Debug.Log($"Started tracking {identifier}");
            _subStatus = Status.Active;
        }

        public void StopTracking()
        {
            if (_subStatus == Status.Inactive)
            {
                Debug.Log($"Tracking of {identifier} already stopped.");
                return;
            }
            Debug.Log($"Stopped tracking {identifier}");
            _subStatus = Status.Inactive;
        }

        private void Update()
        {
            if (_subStatus == Status.Inactive)
                return;

            if (IRToolTracking.Instance == null)
            {
                Debug.LogError("IRToolTracking.Instance is null in Update");
                return;
            }

            long trackingTimestamp = IRToolTracking.Instance.GetTimestamp();
            float[] currentTransform = IRToolTracking.Instance.GetToolTransform(identifier);
            System.Array.Copy(currentTransform, toolTransform, toolTransform.Length);

            if (!float.IsNaN(toolTransform[0]) && toolTransform[7] != 0 && lastUpdate < trackingTimestamp)
            {
                if (!childrenActive)
                {
                    for (int i = 0; i < transform.childCount; i++)
                    {
                        if (childAtIndexActive[i])
                        {
                            transform.GetChild(i).gameObject.SetActive(true);
                        }
                    }
                    childrenActive = true;
                }

                targetRotation.Set(toolTransform[3], toolTransform[4], toolTransform[5], toolTransform[6]);
                targetPosition.Set(toolTransform[0], toolTransform[1], toolTransform[2]);
                lastSpotted = Time.time;

                // Update the transform
                transform.position = targetPosition;
                transform.rotation = targetRotation;

                // If this is the reference tool, update the world coordinate system
                if (isReferenceTool)
                {
                    UpdateReferenceTransform();
                }

                Debug.Log($"Updated {identifier} position: {targetPosition}, rotation: {targetRotation}");
            }
            else if (childrenActive && disableWhenTrackingLost && Time.time - lastSpotted > secondsLostUntilDisable)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    transform.GetChild(i).gameObject.SetActive(false);
                }
                childrenActive = false;
                Debug.Log($"Tracking lost for {identifier}, children disabled");
            }

            lastUpdate = trackingTimestamp;

            if (!isReferenceTool && isRecording && stylus_tip != null && otherTool != null)
            {
                SendPositionsToComputer();
            }
        }

        public void StartRecording()
        {
            if (!isReferenceTool)
            {
                isRecording = true;
                Debug.Log($"Started recording stylus tip positions for {identifier}.");
            }
        }

        public void StopRecording()
        {
            if (!isReferenceTool)
            {
                isRecording = false;
                Debug.Log($"Stopped recording stylus tip positions for {identifier}.");
            }
        }

        private void SendPositionsToComputer()
        {
            if (isReferenceTool) return; // Safety check

            // Get the world to local space matrix of the reference tool
            Matrix4x4 referenceToolWorldToLocal = otherTool.transform.worldToLocalMatrix;

            // Get the stylus tip position in world space
            Vector3 stylusTipWorldPosition = stylus_tip.position;

            // Transform the stylus tip position to the reference tool's local space
            Vector3 stylusTipLocalPosition = referenceToolWorldToLocal.MultiplyPoint3x4(stylusTipWorldPosition);

            string positionData = $"{stylusTipLocalPosition.x},{stylusTipLocalPosition.y},{stylusTipLocalPosition.z}";
            byte[] data = Encoding.UTF8.GetBytes(positionData);
            try
            {
                udpClient.Send(data, data.Length, serverIP, serverPort);
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to send position for {identifier}: {e.Message}");
            }
        }

        public void UpdateReferenceTransform()
        {
            if (isReferenceTool && IRToolTracking.Instance != null)
            {
                IRToolTracking.Instance.UpdateReferenceWorldCoordinateSystem();
                Debug.Log($"Updated reference transform for {identifier}");
            }
        }
    }
}