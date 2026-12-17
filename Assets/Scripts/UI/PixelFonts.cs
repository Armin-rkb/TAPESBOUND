using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Keeps the letters of the pixel font sharp. The UI draws text from a texture the font fills with
/// letters as they are needed, and that texture is smoothed by default: text that lands between two
/// pixels (centred text of an odd width, a name tag above a walking character, a canvas scaled by a
/// fraction) came out blurry. Here every font texture samples its nearest pixel, also each time a font
/// rebuilds its texture for new letters or sizes.
/// </summary>
public static class PixelFonts
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        Font.textureRebuilt -= Sharpen;
        Font.textureRebuilt += Sharpen;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        SharpenAll();
    }

    private static void HandleSceneLoaded(Scene a_scene, LoadSceneMode a_mode)
    {
        SharpenAll();
    }

    /// <summary>
    /// Every font that is loaded.
    /// </summary>
    public static void SharpenAll()
    {
        foreach (Font font in Resources.FindObjectsOfTypeAll<Font>())
        {
            Sharpen(font);
        }
    }

    public static void Sharpen(Font a_font)
    {
        Texture texture = a_font != null && a_font.material != null ? a_font.material.mainTexture : null;
        if (texture != null && texture.filterMode != FilterMode.Point)
        {
            texture.filterMode = FilterMode.Point;
            texture.anisoLevel = 0;
        }
    }
}
