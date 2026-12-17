using NUnit.Framework;
using UnityEngine;

public class RoomTintTests
{
    [Test]
    public void DarknessDimsColoursButKeepsTheirAlpha()
    {
        Color dark = new Color(0.5f, 0.56f, 0.82f, 1f);
        Color tinted = RoomTint.Apply(new Color(1f, 1f, 1f, 0.4f), dark);
        Assert.AreEqual(0.5f, tinted.r, 0.0001f);
        Assert.AreEqual(0.56f, tinted.g, 0.0001f);
        Assert.AreEqual(0.82f, tinted.b, 0.0001f);
        Assert.AreEqual(0.4f, tinted.a, 0.0001f, "A fade in a cutscene still works");
        Assert.AreEqual(Color.white, RoomTint.Apply(Color.white, Color.white), "Lit: everybody in their own colours");
    }

    [Test]
    public void TheBedroomHasItsLightOff()
    {
        string scene = System.IO.File.ReadAllText("Assets/Scenes/MC Bedroom.unity");
        string guid = UnityEditor.AssetDatabase.AssetPathToGUID("Assets/Scripts/Game/RoomTint.cs");
        Assert.IsNotEmpty(guid);
        StringAssert.Contains(guid, scene, "The dark bedroom tints the people in it");
    }
}
