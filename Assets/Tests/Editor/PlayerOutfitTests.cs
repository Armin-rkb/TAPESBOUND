using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public class PlayerOutfitTests
{
    private const string ControllerPath = "Assets/Animations/MC/MC.controller";

    [Test]
    public void EachOutfitHasItsOwnStates()
    {
        int pajamaIdle = Animator.StringToHash("Idle Pajama");
        int pajamaWalk = Animator.StringToHash("Walk Pajama");
        int idle = Animator.StringToHash("Idle");
        int walk = Animator.StringToHash("Walk");

        Assert.IsTrue(PlayerController.IsStateOfOutfit(pajamaIdle, PlayerOutfit.Pajama));
        Assert.IsTrue(PlayerController.IsStateOfOutfit(pajamaWalk, PlayerOutfit.Pajama));
        Assert.IsFalse(PlayerController.IsStateOfOutfit(idle, PlayerOutfit.Pajama), "Normal clothes are wrong in pajamas");
        Assert.IsFalse(PlayerController.IsStateOfOutfit(walk, PlayerOutfit.Pajama));

        Assert.IsTrue(PlayerController.IsStateOfOutfit(idle, PlayerOutfit.Default));
        Assert.IsTrue(PlayerController.IsStateOfOutfit(walk, PlayerOutfit.Default));
        Assert.IsFalse(PlayerController.IsStateOfOutfit(pajamaIdle, PlayerOutfit.Default), "Pajamas are wrong in normal clothes");
        Assert.IsFalse(PlayerController.IsStateOfOutfit(pajamaWalk, PlayerOutfit.Default));
        Assert.IsFalse(PlayerController.IsStateOfOutfit(Animator.StringToHash("OutfitSelect"), PlayerOutfit.Default), "The empty state is never right");
        Assert.IsFalse(PlayerController.IsStateOfOutfit(Animator.StringToHash("OutfitSelect"), PlayerOutfit.Pajama));
    }

    [Test]
    public void PajamaClipsShowOnlyPajamas()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        Assert.IsNotNull(controller);
        foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
        {
            AnimatorState state = child.state;
            bool isPajama = state.name.Contains("Pajama");
            List<Sprite> sprites = SpritesOf(state.motion);
            if (state.name == "OutfitSelect")
            {
                continue;
            }
            Assert.Greater(sprites.Count, 0, state.name + " shows something");
            foreach (Sprite sprite in sprites)
            {
                Assert.AreEqual(isPajama, sprite.name.Contains("_PJ_"), state.name + " shows " + sprite.name);
            }
        }
    }

    [Test]
    public void NoStateOfOneOutfitPassesThroughAnother()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        Assert.AreEqual(0, machine.anyStateTransitions.Length, "Nothing jumps away from the clothes from any state");
        foreach (ChildAnimatorState child in machine.states)
        {
            foreach (AnimatorStateTransition transition in child.state.transitions)
            {
                Assert.AreEqual(0f, transition.duration, child.state.name + " -> " + transition.destinationState.name + " blends sprites");
                if (child.state.name == "OutfitSelect")
                {
                    continue;
                }
                Assert.AreEqual(child.state.name.Contains("Pajama"), transition.destinationState.name.Contains("Pajama"),
                                child.state.name + " -> " + transition.destinationState.name);
            }
        }
    }

    private static List<Sprite> SpritesOf(Motion a_motion)
    {
        List<Sprite> sprites = new List<Sprite>();
        if (a_motion is BlendTree tree)
        {
            foreach (ChildMotion child in tree.children)
            {
                sprites.AddRange(SpritesOf(child.motion));
            }
        }
        else if (a_motion is AnimationClip clip)
        {
            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                foreach (ObjectReferenceKeyframe key in AnimationUtility.GetObjectReferenceCurve(clip, binding))
                {
                    if (key.value is Sprite sprite)
                    {
                        sprites.Add(sprite);
                    }
                }
            }
        }
        return sprites;
    }
}
