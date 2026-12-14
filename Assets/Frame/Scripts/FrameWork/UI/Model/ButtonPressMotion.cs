using Spine.Unity;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ButtonPressMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private SkeletonGraphic pose;

    public void Bind(SkeletonGraphic graphic)
    {
        pose = graphic;
        if (pose && isActiveAndEnabled)
            pose.PlayClip("idle");
    }

    private void OnEnable()
    {
        if (pose)
            pose.PlayClip("idle");
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pose) pose.PlayClip("press");
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (pose) pose.PlayClip("release");
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (pose) pose.PlayClip("release");
    }

    private void OnDisable()
    {
        if (pose)
            pose.StopClip();
    }
}
