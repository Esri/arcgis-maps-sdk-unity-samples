// Copyright 2026 Esri.
// Licensed under the Apache License, Version 2.0.

using System.Collections.Generic;
using Esri.ArcGISMapsSDK.Components;
using Esri.ArcGISMapsSDK.Renderer;
using Esri.ArcGISMapsSDK.Utils.GeoCoord;
using Esri.GameEngine.Geometry;
using Esri.GameEngine.Layers;
using Esri.GameEngine.Layers.Base;
using Esri.Unity;
using UnityEngine;
using UnityEngine.UI;
#if USE_HDRP_PACKAGE
using UnityEngine.Rendering.HighDefinition;
#endif

[DefaultExecutionOrder(-1000)]
public sealed class SplatLayerComparison : MonoBehaviour
{
    [SerializeField] private Camera mapCamera;
    [SerializeField] private RawImage tilesImage;
    [SerializeField] private RectTransform rightPane;
    [SerializeField] private Shader litSceneNode;
    [SerializeField] private Shader unlitSceneNode;

    private readonly List<MeshRenderer> meshes = new();
    private readonly List<GaussianSplatRenderer> splats = new();
    private ArcGISMapComponent map;
    private ArcGISRendererComponent mapRenderer;
    private Camera tilesCamera;
    private RenderTexture target;
    private int originalMask;
    private int tilesLayer;
    private int splatsLayer;
    private int terrainLayer;
    private bool comparingPoints;
    private bool comparisonVisible = true;

    private void Awake()
    {
        map = mapCamera ? mapCamera.GetComponentInParent<ArcGISMapComponent>() : null;
        if (map)
        {
            // Start the map and its renderer together so Play mode owns the streamed resources.
            map.enabled = true;
            mapRenderer = map.GetComponentInChildren<ArcGISRendererComponent>(true);
            if (mapRenderer) mapRenderer.enabled = true;
            mapCamera.GetComponent<ArcGISCameraComponent>().enabled = true;
        }
    }

    private void Start()
    {
        tilesLayer = LayerMask.NameToLayer("Comparison Mesh");
        splatsLayer = LayerMask.NameToLayer("Comparison Splats");
        terrainLayer = LayerMask.NameToLayer("Comparison Terrain");
        if (!mapCamera || !tilesImage || !litSceneNode || !unlitSceneNode || tilesLayer < 0 || splatsLayer < 0 || terrainLayer < 0)
        {
            Debug.LogError("The comparison requires its scene camera, image, SDK shaders and render layers.", this);
            enabled = false;
            return;
        }

        if (!mapRenderer)
        {
            Debug.LogError("The comparison camera must belong to the map with its ArcGIS renderer.", this);
            enabled = false;
            return;
        }
        originalMask = mapCamera.cullingMask;
        var cameraObject = new GameObject("Left Comparison Camera");
        cameraObject.transform.SetParent(mapCamera.transform, false);
        tilesCamera = cameraObject.AddComponent<Camera>();
        tilesCamera.CopyFrom(mapCamera);
        tilesCamera.depth = mapCamera.depth - 1;
        tilesCamera.cullingMask = (originalMask | 1 | (1 << tilesLayer) | (1 << terrainLayer)) & ~(1 << splatsLayer);
#if USE_HDRP_PACKAGE
        if (mapCamera.TryGetComponent<HDAdditionalCameraData>(out var hdCamera))
        {
            hdCamera.CopyTo(cameraObject.AddComponent<HDAdditionalCameraData>());
        }
#endif
        SetVisible(comparisonVisible);
    }

    public bool SelectSite(string leftName, string rightName, double longitude, double latitude,
        double altitude, double heading, double pitch, out string leftCaption)
    {
        leftCaption = null;
        var layers = map.Map.Layers;
        ArcGISLayer left = null;
        ArcGISLayer right = null;
        var count = layers.GetSize();
        for (ulong i = 0; i < count; ++i)
        {
            var layer = layers.At(i);
            if (layer.Name == leftName) left = layer;
            if (layer.Name == rightName) right = layer;
        }
        leftCaption = left switch
        {
            ArcGISPointCloudLayer _ => "Point Cloud Scene Layer",
            ArcGISIntegratedMeshLayer _ => "Integrated Mesh Layer",
            ArcGISOGC3DTilesLayer _ => "3D Tiles Layer",
            _ => null
        };
        if (leftCaption == null || !(right is ArcGISGaussianSplatLayer))
        {
            Debug.LogError($"Invalid comparison pair: {leftName} / {rightName}.", this);
            return false;
        }
        for (ulong i = 0; i < count; ++i)
        {
            var layer = layers.At(i);
            layer.IsVisible = layer.Name == leftName || layer.Name == rightName;
        }
        comparingPoints = left is ArcGISPointCloudLayer;
        SetVisible(comparisonVisible);
        var wgs84 = ArcGISSpatialReference.WGS84();
        map.OriginPosition = new ArcGISPoint(longitude, latitude, 0, wgs84);
        var location = mapCamera.GetComponent<ArcGISLocationComponent>();
        location.Position = new ArcGISPoint(longitude, latitude, altitude, wgs84);
        location.Rotation = new ArcGISRotation(heading, pitch, 0);
        return true;
    }

    public void SetVisible(bool visible)
    {
        comparisonVisible = visible;
        UpdateRightPane();
        if (tilesCamera)
        {
            tilesCamera.enabled = visible && isActiveAndEnabled;
            tilesImage.enabled = tilesCamera.enabled;
            // SDK point clouds use indirect draws on Default rather than a MeshRenderer's layer.
            int exclude = (1 << tilesLayer) | (comparingPoints ? 1 : 0);
            mapCamera.cullingMask = (originalMask | (1 << splatsLayer) | (1 << terrainLayer)) & ~exclude;
            if (!tilesCamera.enabled)
            {
                ReleaseTarget();
            }
        }
    }

    public void SetSplit(float fraction)
    {
        tilesImage.rectTransform.anchorMax = new Vector2(fraction, 1);
        tilesImage.uvRect = new Rect(0, 0, fraction, 1);
        UpdateRightPane();
    }

    private void UpdateRightPane() =>
        rightPane.anchorMin = new Vector2(comparisonVisible ? tilesImage.rectTransform.anchorMax.x : 0f, 0f);

    private void OnEnable()
    {
        SetVisible(comparisonVisible);
    }

    private void LateUpdate()
    {
        // Streamed objects come and go as the camera moves. Terrain uses its own shader
        // and stays on the shared layer, so both views have the same basemap and elevation.
        mapRenderer.GetComponentsInChildren(false, meshes);
        foreach (var mesh in meshes)
        {
            var material = mesh.sharedMaterial;
            if (material)
            {
                int layer = material.shader == litSceneNode || material.shader == unlitSceneNode ? tilesLayer : terrainLayer;
                if (mesh.gameObject.layer != layer) mesh.gameObject.layer = layer;
            }
        }
        mapRenderer.GetComponentsInChildren(false, splats);
        foreach (var splat in splats)
        {
            if (splat.gameObject.layer != splatsLayer)
            {
                splat.gameObject.layer = splatsLayer;
            }
        }

        if (!comparisonVisible)
        {
            return;
        }
        int width = Mathf.Max(1, mapCamera.pixelWidth);
        int height = Mathf.Max(1, mapCamera.pixelHeight);
        if (!target || target.width != width || target.height != height)
        {
            ReleaseTarget();
            target = new RenderTexture(width, height, 24) { name = "Left Comparison View" };
            tilesCamera.targetTexture = target;
            tilesImage.texture = target;
        }

        // Crop the image, not the camera frustum: corresponding streets must stay aligned.
        tilesCamera.nearClipPlane = mapCamera.nearClipPlane;
        tilesCamera.farClipPlane = mapCamera.farClipPlane;
        tilesCamera.fieldOfView = mapCamera.fieldOfView;
        tilesCamera.aspect = mapCamera.aspect;
        tilesCamera.projectionMatrix = mapCamera.projectionMatrix;
    }

    private void ReleaseTarget()
    {
        if (!target)
        {
            return;
        }
        if (tilesImage) tilesImage.texture = null;
        if (tilesCamera) tilesCamera.targetTexture = null;
        target.Release();
        Destroy(target);
        target = null;
    }

    private void OnDisable()
    {
        if (tilesCamera)
        {
            tilesCamera.enabled = false;
            if (mapCamera) mapCamera.cullingMask = originalMask;
        }
        if (tilesImage) tilesImage.enabled = false;
        ReleaseTarget();
    }

    private void OnDestroy()
    {
        if (tilesCamera)
        {
            Destroy(tilesCamera.gameObject);
        }
    }
}
