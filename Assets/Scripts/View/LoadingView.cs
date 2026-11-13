using System.Collections;
using System.Collections.Generic;
using FrameWork.UI;
//using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

public class LoadingView : ViewBase
{
    [SerializeField] private Slider _slider;
    [SerializeField] private Text _progressText;

    private float wait = 3f;
    private float initTime;

    private bool loadFin = false;

    protected override void OnShowView(ViewContextData data)
    {
        initTime = Time.time;
        _slider.value = 0;
    }

    protected override void OnViewUpdate()
    {
        float sliderValue = (Time.time - initTime) / wait;
        float curSlider = _slider.value;
        if (curSlider < sliderValue)
        {
            _slider.value = sliderValue;
        }
        if (sliderValue > 1f)
        {
            sliderValue = 1f;
            if (loadFin)
            {
                CloseView();
            }
        }
        //_progressText.text = math.floor(sliderValue*100) + "%";
        _progressText.text = Mathf.Floor(sliderValue*100) + "%";
    }

    public void TryClose()
    {
        loadFin = true;
        if (_slider.value < 1)
        {
            return;
        }
        CloseView();
    }
    
    /// <summary>
    /// 设置等待时间，并自动关闭
    /// </summary>
    /// <param name="time"></param>
    public void WaitClose(float time)
    {
        loadFin = true;
        wait = time;
        initTime = Time.time;
    }
}
