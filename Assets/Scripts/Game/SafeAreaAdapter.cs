using System;
using UnityEngine;
using System.Collections.Generic;

public class SafeAreaAdapter : MonoBehaviour
{
    [SerializeField] private float upOffset = 40;//向上偏移的距离
    private RectTransform rectTransform;
    private Rect lastSafeArea;
    private int lastWidth;
    private int lastHeight;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        Apply();
    }

    private void Update()
    {
        if (lastSafeArea != Screen.safeArea ||
            lastWidth != Screen.width ||
            lastHeight != Screen.height)
        {
            Apply();
        }
    }

    private void Apply()
    {
        Rect safeArea = Screen.safeArea;

        lastSafeArea = safeArea;
        lastWidth = Screen.width;
        lastHeight = Screen.height;

        float topAnchor = (safeArea.yMax + upOffset) / Screen.height;
        if(topAnchor > 1) return;
        
        rectTransform.anchorMin = new Vector2(0f, 0f);
        rectTransform.anchorMax = new Vector2(1f, topAnchor);

        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
