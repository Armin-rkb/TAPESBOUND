using UnityEngine;
using UnityEngine.U2D;

/// <summary>
/// On a phone held upright the picture is as wide as the screen allows: whole number scaling would leave
/// it much smaller there. The picture is first scaled by whole numbers and only the last step is
/// stretched, without smoothing, so the pixels stay sharp. Held sideways (or on a computer) nothing changes.
/// The touch controls add this to the camera by themselves.
/// </summary>
[RequireComponent(typeof(Camera), typeof(PixelPerfectCamera))]
public class PortraitFill : MonoBehaviour
{
    private PixelPerfectCamera pixelPerfect = null;
    private Camera view = null;

    /// <summary>
    /// Put a PortraitFill on a_camera when it has a Pixel Perfect Camera and none yet.
    /// </summary>
    public static void EnsureOn(Camera a_camera)
    {
        if (a_camera != null && a_camera.GetComponent<PortraitFill>() == null && a_camera.GetComponent<PixelPerfectCamera>() != null)
        {
            a_camera.gameObject.AddComponent<PortraitFill>();
        }
    }

    /// <summary>
    /// Fill the width only when the screen is upright and both sides of the picture are cropped.
    /// </summary>
    public static bool ShouldFill(int a_screenWidth, int a_screenHeight, bool a_cropX, bool a_cropY)
    {
        return a_cropX && a_cropY && a_screenHeight > a_screenWidth;
    }

    private void Awake()
    {
        pixelPerfect = GetComponent<PixelPerfectCamera>();
        view = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        pixelPerfect.stretchFill = ShouldFill(Screen.width, Screen.height, pixelPerfect.cropFrameX, pixelPerfect.cropFrameY);
    }

    // The Pixel Perfect Camera smooths a stretched picture, keep it sharp. Runs after its own OnPostRender.
    private void OnPostRender()
    {
        if (pixelPerfect.stretchFill && view.activeTexture != null)
        {
            view.activeTexture.filterMode = FilterMode.Point;
        }
    }
}
