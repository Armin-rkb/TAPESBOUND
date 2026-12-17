using UnityEngine;
using UnityEngine.U2D;

/// <summary>
/// On a phone held upright whole number scaling can leave the picture much narrower than the screen.
/// Only then (less than MinWidthShare of the width) the picture is scaled by whole numbers and the last
/// step stretched without smoothing. Such a stretch makes some pixels a little wider than others, which
/// makes text look uneven, so on almost every phone (whole numbers fill 70% or more) the picture stays at whole
/// numbers and every pixel, and every letter, stays sharp. Held sideways (or on a computer) nothing changes.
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

    // Below this share of the screen's width the picture is stretched to fill it.
    public const float MinWidthShare = 0.7f;
    public const int PictureWidth = 256;

    /// <summary>
    /// Fill the width only when the screen is upright, both sides of the picture are cropped and whole
    /// numbers would leave the picture narrower than MinWidthShare of the screen.
    /// </summary>
    public static bool ShouldFill(int a_screenWidth, int a_screenHeight, bool a_cropX, bool a_cropY)
    {
        if (!a_cropX || !a_cropY || a_screenHeight <= a_screenWidth)
        {
            return false;
        }
        int whole = Mathf.Max(1, a_screenWidth / PictureWidth);
        return whole * PictureWidth < MinWidthShare * a_screenWidth;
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
