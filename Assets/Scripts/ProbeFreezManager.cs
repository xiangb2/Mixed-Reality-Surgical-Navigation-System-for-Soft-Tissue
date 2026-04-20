using UnityEngine;
using System.Collections.Generic;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace IRToolTrack
{
    public class ProbeFreezManager : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Reference to the Needle GameObject that contains the shaft and tip")]
        public GameObject needleObject;

        [Tooltip("Reference to the AblationVolume GameObject under Needle")]
        public GameObject ablationVolume;

        private List<GameObject> frozenProbes = new List<GameObject>();
        private int frozenProbeCounter = 0;
        private Transform frozenProbesParent;

        void Start()
        {
            // Create parent for frozen probes
            GameObject parent = new GameObject("FrozenProbesContainer");
            frozenProbesParent = parent.transform;

            Debug.Log("ProbeFreezManager initialized");
        }

        public void FreezeCurrentProbe()
        {
            // Check if needle and ablation volume exist and ablation is active
            if (needleObject == null || ablationVolume == null)
            {
                Debug.LogWarning("Needle or ablation volume reference is missing");
                return;
            }

            // Only freeze if ablation volume is currently active
            if (!ablationVolume.activeInHierarchy)
            {
                Debug.Log("Ablation volume is not active. Say 'ablate' first before freezing.");
                return;
            }

            // Create container for this frozen probe
            GameObject frozenContainer = new GameObject($"FrozenProbe_{frozenProbeCounter++}");
            frozenContainer.transform.SetParent(frozenProbesParent);

            // Create frozen needle shaft (visual only)
            Transform needleShaft = needleObject.transform.Find("NeedleShaft");
            if (needleShaft != null)
            {
                GameObject frozenNeedle = new GameObject("FrozenNeedle");
                frozenNeedle.transform.SetParent(frozenContainer.transform);
                frozenNeedle.transform.position = needleShaft.position;
                frozenNeedle.transform.rotation = needleShaft.rotation;
                frozenNeedle.transform.localScale = needleShaft.localScale;

                // Copy only the mesh renderer components with original materials
                MeshFilter originalMesh = needleShaft.GetComponent<MeshFilter>();
                MeshRenderer originalRenderer = needleShaft.GetComponent<MeshRenderer>();

                if (originalMesh != null && originalRenderer != null)
                {
                    MeshFilter newMesh = frozenNeedle.AddComponent<MeshFilter>();
                    MeshRenderer newRenderer = frozenNeedle.AddComponent<MeshRenderer>();

                    newMesh.mesh = originalMesh.mesh;

                    // Use the original materials directly (shared materials)
                    newRenderer.materials = originalRenderer.materials;
                }

                // Copy any child visual components
                foreach (Transform child in needleShaft)
                {
                    CopyVisualOnly(child.gameObject, frozenNeedle.transform);
                }
            }

            // Create frozen ablation volume (visual only)
            GameObject frozenAblation = new GameObject("FrozenAblation");
            frozenAblation.transform.SetParent(frozenContainer.transform);
            frozenAblation.transform.position = ablationVolume.transform.position;
            frozenAblation.transform.rotation = ablationVolume.transform.rotation;
            frozenAblation.transform.localScale = ablationVolume.transform.localScale;

            // Copy ablation visual components with original materials
            MeshFilter ablationMesh = ablationVolume.GetComponent<MeshFilter>();
            MeshRenderer ablationRenderer = ablationVolume.GetComponent<MeshRenderer>();

            if (ablationMesh != null && ablationRenderer != null)
            {
                MeshFilter newMesh = frozenAblation.AddComponent<MeshFilter>();
                MeshRenderer newRenderer = frozenAblation.AddComponent<MeshRenderer>();

                newMesh.mesh = ablationMesh.mesh;

                // Use the original materials directly (shared materials)
                newRenderer.materials = ablationRenderer.materials;
            }

            // Copy child visuals of ablation volume
            foreach (Transform child in ablationVolume.transform)
            {
                CopyVisualOnly(child.gameObject, frozenAblation.transform);
            }

            // Add to list for management
            frozenProbes.Add(frozenContainer);

            Debug.Log($"Frozen probe created at position: {frozenContainer.transform.position}");
        }

        private void CopyVisualOnly(GameObject source, Transform parent)
        {
            GameObject copy = new GameObject(source.name);
            copy.transform.SetParent(parent);
            copy.transform.position = source.transform.position;
            copy.transform.rotation = source.transform.rotation;
            copy.transform.localScale = source.transform.localScale;

            MeshFilter sourceMesh = source.GetComponent<MeshFilter>();
            MeshRenderer sourceRenderer = source.GetComponent<MeshRenderer>();

            if (sourceMesh != null && sourceRenderer != null)
            {
                MeshFilter newMesh = copy.AddComponent<MeshFilter>();
                MeshRenderer newRenderer = copy.AddComponent<MeshRenderer>();

                newMesh.mesh = sourceMesh.mesh;

                // Use the original materials directly (shared materials)
                newRenderer.materials = sourceRenderer.materials;
            }

            // Recursively copy children
            foreach (Transform child in source.transform)
            {
                CopyVisualOnly(child.gameObject, copy.transform);
            }
        }

        public void ClearAllFrozenProbes()
        {
            foreach (GameObject frozen in frozenProbes)
            {
                if (frozen != null)
                    Destroy(frozen);
            }
            frozenProbes.Clear();
            frozenProbeCounter = 0;
            Debug.Log("All frozen probes cleared");
        }

        public void ClearLastFrozenProbe()
        {
            if (frozenProbes.Count > 0)
            {
                GameObject lastFrozen = frozenProbes[frozenProbes.Count - 1];
                if (lastFrozen != null)
                    Destroy(lastFrozen);
                frozenProbes.RemoveAt(frozenProbes.Count - 1);
                Debug.Log("Last frozen probe cleared");
            }
        }
    }
}