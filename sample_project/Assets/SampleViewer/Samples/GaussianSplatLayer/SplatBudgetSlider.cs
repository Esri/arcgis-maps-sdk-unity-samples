// Copyright 2026 Esri.
// Licensed under the Apache License, Version 2.0.

using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SplatBudgetSlider : Slider
{
    public bool IsAdjusting => IsPressed();
    public event Action<float> Released;

    public override void OnPointerUp(PointerEventData eventData)
    {
        bool wasPressed = IsPressed();
        base.OnPointerUp(eventData);
        if (wasPressed && !IsPressed())
        {
            Released?.Invoke(value);
        }
    }
}
