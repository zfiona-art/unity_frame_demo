using UnityEngine;

/// <summary>
/// 让挂载物体缓慢旋转，适合光效、光环等装饰性元素
/// </summary>
public class RotateLight : MonoBehaviour
{
    [SerializeField]
    private Vector3 rotationAxis = Vector3.forward;

    [SerializeField]
    [Tooltip("每秒旋转角度")]
    private float speed = 30f;

    void Update()
    {
        transform.Rotate(rotationAxis.normalized * (speed * Time.deltaTime));
    }
}
