using UnityEngine;
using TMPro;

public class DistanceDisplay : MonoBehaviour
{
    // Reference to the NeedleTumorTracker component
    public IRToolTrack.NeedleTumorTracker tumorTracker;

    // Reference to the TextMeshPro component
    private TextMeshPro textDisplay;

    // Format for the distance display (e.g., "D: 10 mm")
    public string displayFormat = "D: {0:F1} mm";

    // Optional: Update frequency (set to 0 for every frame)
    public float updateInterval = 0.1f;
    private float lastUpdateTime;

    void Start()
    {
        // Get the TextMeshPro component
        textDisplay = GetComponent<TextMeshPro>();

        // Set initial text
        if (textDisplay != null)
        {
            textDisplay.text = string.Format(displayFormat, 0);
        }

        // Validate the tumor tracker reference
        if (tumorTracker == null)
        {
            Debug.LogError("No NeedleTumorTracker assigned to DistanceDisplay");
        }
    }

    void Update()
    {
        // Check if it's time to update
        if (Time.time - lastUpdateTime < updateInterval)
            return;

        lastUpdateTime = Time.time;

        // Update the display if we have valid references
        if (textDisplay != null && tumorTracker != null)
        {
            // Get the current distance (convert from Unity units to mm)
            float distanceInMm = tumorTracker.CurrentDistance * 1000f;

            // Update the text
            textDisplay.text = string.Format(displayFormat, distanceInMm);
        }
    }
}
