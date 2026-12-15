// Copyright 2026 Esri.
// Licensed under the Apache License, Version 2.0.

using System.Globalization;
using Esri.GameEngine.Layers;
using UnityEngine;
using UnityEngine.UI;

public sealed class GaussianSplatControls : MonoBehaviour
{
    [SerializeField] private BostonLayerComparison comparison;
    [SerializeField] private Slider divider;
    [SerializeField] private GameObject layerLabels;
    [SerializeField] private GameObject instructions;
    [SerializeField] private GameObject settingsButton;
    [SerializeField] private RectTransform settings;
    [SerializeField] private GameObject locations;
    [SerializeField] private RectTransform locationArrow;
    [SerializeField] private Toggle compareToggle;
    [SerializeField] private GameObject switchOff;
    [SerializeField] private GameObject switchOn;
    [SerializeField] private Slider budget;
    [SerializeField] private Text budgetValue;
    private float previousBudget;

    private void OnEnable()
    {
        previousBudget = ArcGISGaussianSplatLayer.SplatBudgetFactor;
        SetBudget(budget.value);
        SetComparison(compareToggle.isOn);
        comparison.SetSplit(divider.normalizedValue);
    }

    private void OnDisable()
    {
        ArcGISGaussianSplatLayer.SplatBudgetFactor = previousBudget;
    }

    public void SetBudget(float step)
    {
        float factor = step / 10f;
        ArcGISGaussianSplatLayer.SplatBudgetFactor = factor;
        budgetValue.text = factor.ToString("0.0", CultureInfo.InvariantCulture);
    }

    public void SetComparison(bool visible)
    {
        comparison.SetVisible(visible);
        divider.gameObject.SetActive(visible);
        switchOff.SetActive(!visible);
        switchOn.SetActive(visible);
        layerLabels.SetActive(visible && !settings.gameObject.activeSelf);
    }

    public void ToggleSettings()
    {
        bool open = !settings.gameObject.activeSelf;
        SetLocations(false);
        settings.gameObject.SetActive(open);
        settingsButton.SetActive(!open);
        layerLabels.SetActive(!open && compareToggle.isOn);
        if (open) instructions.SetActive(false);
    }

    public void ToggleInstructions()
    {
        if (settings.gameObject.activeSelf) ToggleSettings();
        instructions.SetActive(!instructions.activeSelf);
    }

    public void ToggleLocations() => SetLocations(!locations.activeSelf);

    private void SetLocations(bool open)
    {
        locations.SetActive(open);
        locationArrow.localRotation = Quaternion.Euler(0, 0, open ? 180 : 0);
        settings.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, open ? 496 : 346);
    }
}
