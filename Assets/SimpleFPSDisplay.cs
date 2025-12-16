using UnityEngine;

public class SimpleFPSDisplay : MonoBehaviour
{
    float deltaTime = 0.0f;

    void Update()
    {
        // Calculate the time it took to process the last frame (unscaled to work even if paused)
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;
    }

    void OnGUI()
    {
        int w = Screen.width, h = Screen.height;

        GUIStyle style = new GUIStyle();

        // align top-left
        Rect rect = new Rect(20, 20, w, h * 2 / 100);
        style.alignment = TextAnchor.UpperLeft;
        style.fontSize = h * 4 / 100; // Scale font size with height
        style.normal.textColor = new Color(0.0f, 1.0f, 0.0f, 1.0f); // Green color

        // Calculate FPS
        float msec = deltaTime * 1000.0f;
        float fps = 1.0f / deltaTime;
        string text = string.Format("{0:0.0} ms ({1:0.} fps)", msec, fps);

        GUI.Label(rect, text, style);
    }
}