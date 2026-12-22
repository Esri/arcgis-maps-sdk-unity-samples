// Copyright 2026 Esri.
// Licensed under the Apache License, Version 2.0.

using System.Globalization;
using Esri.GameEngine.Layers;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GaussianSplatControls : MonoBehaviour
{
    [System.Serializable]
    private struct Site
    {
        public string name, leftLayer, splatLayer;
        public double longitude, latitude, altitude, heading, pitch;
    }

    [SerializeField] private SplatLayerComparison comparison;
    [SerializeField] private Slider divider;
    [SerializeField] private GameObject layerLabels;
    [SerializeField] private Button viewerButton;
    [SerializeField] private GameObject settingsButton;
    [SerializeField] private RectTransform settings;
    [SerializeField] private GameObject locations;
    [SerializeField] private RectTransform locationArrow;
    [SerializeField] private Site[] sites;
    [SerializeField] private Button locationRow;
    [SerializeField] private RectTransform selectionMark;
    [SerializeField] private Text currentLocation;
    [SerializeField] private Text leftCaption;
    [SerializeField] private Toggle compareToggle;
    [SerializeField] private GameObject switchOff;
    [SerializeField] private GameObject switchOn;
    [SerializeField] private SplatBudgetSlider budget;
    [SerializeField] private Text budgetValue;
    private float previousBudget;
    private Button[] rows;
    private Color selectedColor;
    private int selectedSite;
    private bool labelsDismissed;
    private float initialSplit;

    private void Awake()
    {
        // The viewer supplies its own animated menu button when it loads this scene additively.
        const string viewerScene = "SampleViewer";
        viewerButton.gameObject.SetActive(!SceneManager.GetSceneByName(viewerScene).isLoaded);
        viewerButton.onClick.AddListener(() => SceneManager.LoadSceneAsync(viewerScene));

        initialSplit = divider.normalizedValue;
        rows = new Button[sites.Length];
        selectedColor = locationRow.targetGraphic.color;
        var choices = (RectTransform)locations.transform;
        float rowHeight = ((RectTransform)locationRow.transform).rect.height;
        for (int i = 0; i < sites.Length; ++i)
        {
            var row = i == 0 ? locationRow : Instantiate(locationRow, choices);
            rows[i] = row;
            row.name = sites[i].name;
            row.GetComponentInChildren<Text>(true).text = sites[i].name;
            ((RectTransform)row.transform).anchoredPosition = new Vector2(0, -i * rowHeight);
            int index = i;
            row.onClick.AddListener(() => SelectSite(index));
            if (i != 0) row.targetGraphic.color = Color.clear;
        }
        selectionMark.SetParent(locationRow.transform, false);
        choices.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, sites.Length * rowHeight);
    }

    private void SelectSite(int index)
    {
        var site = sites[index];
        if (!comparison.SelectSite(site.leftLayer, site.splatLayer, site.longitude, site.latitude,
            site.altitude, site.heading, site.pitch, out var caption)) return;

        rows[selectedSite].targetGraphic.color = Color.clear;
        rows[index].targetGraphic.color = selectedColor;
        selectionMark.SetParent(rows[index].transform, false);
        selectedSite = index;
        currentLocation.text = site.name;
        leftCaption.text = caption;
        labelsDismissed = false;
        divider.normalizedValue = initialSplit;
        SetSettings(false);
    }

    private void OnEnable()
    {
        previousBudget = ArcGISGaussianSplatLayer.SplatBudgetFactor;
        budget.Released += SetBudget;
        SetBudget(budget.value);
        SetComparison(compareToggle.isOn);
        comparison.SetSplit(divider.normalizedValue);
    }

    private void OnDisable()
    {
        budget.Released -= SetBudget;
        ApplyBudget(previousBudget);
    }

    public void SetBudget(float step)
    {
        float factor = step / 10f;
        // Preview pointer changes locally. Keyboard changes have no pointer release.
        if (!budget.IsAdjusting)
        {
            factor = ApplyBudget(factor);
            budget.SetValueWithoutNotify(factor * 10f);
        }
        budgetValue.text = factor.ToString("0.0", CultureInfo.InvariantCulture);
    }

    private float ApplyBudget(float factor)
    {
        if (ArcGISGaussianSplatLayer.SplatBudgetFactor == factor) return factor;

        try
        {
            ArcGISGaussianSplatLayer.SplatBudgetFactor = factor;
            return factor;
        }
        catch (System.Exception error) when (error.Message.Contains("boost shared_lock has no mutex"))
        {
            // SDK 2.5 reports this native lock failure as a plain System.Exception.
            float current = ArcGISGaussianSplatLayer.SplatBudgetFactor;
            Debug.LogWarning($"Could not set the splat budget factor to {factor}. Current factor: {current}. {error.Message}", this);
            return current;
        }
    }

    public void SetComparison(bool visible)
    {
        comparison.SetVisible(visible);
        divider.gameObject.SetActive(visible);
        switchOff.SetActive(!visible);
        switchOn.SetActive(visible);
        UpdateLayerLabels();
    }

    public void DismissLayerLabels()
    {
        labelsDismissed = true;
        UpdateLayerLabels();
    }

    private void UpdateLayerLabels() =>
        layerLabels.SetActive(!labelsDismissed && divider.gameObject.activeSelf && !settings.gameObject.activeSelf);

    public void ToggleSettings() => SetSettings(!settings.gameObject.activeSelf);

    public void SetSettings(bool open)
    {
        SetLocations(false);
        settings.gameObject.SetActive(open);
        settingsButton.SetActive(!open);
        UpdateLayerLabels();
    }

    public void ToggleLocations() => SetLocations(!locations.activeSelf);

    private void SetLocations(bool open)
    {
        locations.SetActive(open);
        locationArrow.localRotation = Quaternion.Euler(0, 0, open ? 180 : 0);
        float choicesHeight = ((RectTransform)locations.transform).rect.height;
        settings.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 346 + (open ? choicesHeight : 0));
    }
}
