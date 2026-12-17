using UnityEngine;
using UnityEngine.U2D;

/// <summary>
/// Puts the camera on the pixel grid while it renders. The camera follows the player at in-between
/// positions; the Pixel Perfect Camera then shifts the world by the leftover part of a pixel, but not the
/// text box, menus and other UI drawn by the same camera, so they shook and blurred while walking.
/// With the camera itself on the grid there is nothing left over. Its real position comes back after
/// rendering, so following, cutscenes and screen shake work as before.
/// The touch controls add this to the camera by themselves.
/// </summary>
[DefaultExecutionOrder(10000)]
[RequireComponent(typeof(Camera), typeof(PixelPerfectCamera))]
public class PixelSnapCamera : MonoBehaviour
{
    private PixelPerfectCamera pixelPerfect = null;
    private Vector3 unsnappedPosition;
    private bool isSnapped = false;

    public static void EnsureOn(Camera a_camera)
    {
        if (a_camera != null && a_camera.GetComponent<PixelSnapCamera>() == null && a_camera.GetComponent<PixelPerfectCamera>() != null)
        {
            a_camera.gameObject.AddComponent<PixelSnapCamera>();
        }
    }

    /// <summary>
    /// a_position on the grid of a_pixelsPerUnit, z as it is.
    /// </summary>
    public static Vector3 Snap(Vector3 a_position, float a_pixelsPerUnit)
    {
        if (a_pixelsPerUnit <= 0f)
        {
            return a_position;
        }
        return new Vector3(Mathf.Round(a_position.x * a_pixelsPerUnit) / a_pixelsPerUnit, Mathf.Round(a_position.y * a_pixelsPerUnit) / a_pixelsPerUnit, a_position.z);
    }

    private void Awake()
    {
        pixelPerfect = GetComponent<PixelPerfectCamera>();
    }

    // After everything else moved the camera this frame.
    private void LateUpdate()
    {
        Restore();
        unsnappedPosition = transform.position;
        transform.position = Snap(unsnappedPosition, pixelPerfect.assetsPPU);
        isSnapped = true;
    }

    private void OnPostRender()
    {
        Restore();
    }

    private void Restore()
    {
        if (isSnapped)
        {
            transform.position = unsnappedPosition;
            isSnapped = false;
        }
    }
}
