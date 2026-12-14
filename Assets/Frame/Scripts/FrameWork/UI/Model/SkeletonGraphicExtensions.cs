using System;
using Spine;
using Spine.Unity;
using UnityEngine;
using System.Collections;

internal static class SkeletonGraphicExtensions
{
    internal static TrackEntry PlayClip(this SkeletonGraphic graphic, string clip, bool loop = false)
    {
        graphic.Initialize(false);
        graphic.AnimationState.ClearTracks();
        graphic.Skeleton.SetToSetupPose();
        return graphic.AnimationState.SetAnimation(0, clip, loop);
    }

    // The prefab rect records the attachment size in Spine units.
    internal static void FitSize(this SkeletonGraphic graphic, Vector2 size)
    {
        var target = graphic.rectTransform;
        var canvas = graphic.canvas ? graphic.canvas : graphic.GetComponentInParent<Canvas>(true);
        var source = target.rect.size * canvas.referencePixelsPerUnit;
        target.localScale = new Vector3(size.x / source.x, size.y / source.y, 1);
    }

    internal static void FitTo(this SkeletonGraphic graphic, RectTransform bounds)
    {
        var target = graphic.rectTransform;
        target.position = bounds.TransformPoint(bounds.rect.center);
        target.rotation = bounds.rotation;
        var size = Vector2.Scale(bounds.rect.size, bounds.lossyScale) / (Vector2)target.parent.lossyScale;
        graphic.FitSize(size);
    }

    internal static void StopClip(this SkeletonGraphic graphic)
    {
        if (graphic && graphic.IsValid) graphic.AnimationState.ClearTracks();
    }

    // Only paths with a runtime destination need a coroutine. Spine owns playback and completion.
    internal static void MoveAlong(this SkeletonGraphic graphic, Action<float> move)
    {
        var entry = graphic.AnimationState.GetCurrent(0);
        IEnumerator Travel()
        {
            while (true)
            {
                if (entry.Delay <= 0) move(Mathf.Clamp01(entry.AnimationTime / entry.Animation.Duration));
                yield return null;
            }
        }

        var travel = graphic.StartCoroutine(Travel());
        void Stop(TrackEntry _)
        {
            if (travel != null && graphic) graphic.StopCoroutine(travel);
            travel = null;
        }
        entry.End += Stop;
        entry.Complete += finished =>
        {
            Stop(finished);
            move(1);
        };
    }
}
