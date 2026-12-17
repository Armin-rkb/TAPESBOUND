using UnityEngine;

/// <summary>
/// The whole number the 256x224 picture is scaled by on a screen, for UI drawn straight on the screen
/// (not on the picture) so its pixels match the picture's and its letters stay sharp.
/// </summary>
public static class PixelScale
{
    public const float PictureWidth = 256f;
    public const float PictureHeight = 224f;

    public static int Whole(float a_screenWidth, float a_screenHeight)
    {
        return Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(a_screenWidth / PictureWidth, a_screenHeight / PictureHeight)));
    }
}
