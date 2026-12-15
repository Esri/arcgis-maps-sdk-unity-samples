// Copyright 2026 Esri.
// Licensed under the Apache License, Version 2.0.

using System.Collections.Generic;
using Esri.ArcGISMapsSDK.Components;
using Esri.ArcGISMapsSDK.Renderer;
using UnityEngine;
using UnityEngine.UI;
#if USE_HDRP_PACKAGE
using UnityEngine.Rendering.HighDefinition;
#endif

[DefaultExecutionOrder(-1000)]
public sealed class BostonLayerComparison : MonoBehaviour
{
    [SerializeField] private Camera mapCamera;
    [SerializeField] private RawImage tilesImage;
    [SerializeField] private Shader litSceneNode;
    [SerializeField] private Shader unlitSceneNode;

    private readonly List<MeshRenderer> meshes = new();
    private readonly List<GaussianSplatRenderer> splats = new();
    private ArcGISRendererComponent mapRenderer;
    private Camera tilesCamera;
    private RenderTexture target;
    private int originalMask;
    private int tilesLayer;
    private int splatsLayer;
    private bool comparisonVisible = true;

    private void Awake()
    {
        var map = mapCamera ? mapCamera.GetComponentInParent<ArcGISMapComponent>() : null;
        if (map)
        {
            // Start the map and its renderer together so Play mode owns the streamed resources.
            map.enabled = true;
            mapRenderer = map.GetComponentInChildren<ArcGISRendererComponent>(true);
            if (mapRenderer) mapRenderer.enabled = true;
        }
    }

    private void Start()
    {
        tilesLayer = LayerMask.NameToLayer("Boston 3D Tiles");
        splatsLayer = LayerMask.NameToLayer("Boston Splats");
        if (!mapCamera || !tilesImage || !litSceneNode || !unlitSceneNode || tilesLayer < 0 || splatsLayer < 0)
        {
            Debug.LogError("The Boston comparison requires its scene camera, image, SDK shaders and two render layers.", this);
            enabled = false;
            return;
        }

        if (!mapRenderer)
        {
            Debug.LogError("The comparison camera must belong to the Boston map with its ArcGIS renderer.", this);
            enabled = false;
            return;
        }
        originalMask = mapCamera.cullingMask;
        var cameraObject = new GameObject("Boston 3D Tiles Camera");
        cameraObject.transform.SetParent(mapCamera.transform, false);
        tilesCamera = cameraObject.AddComponent<Camera>();
        tilesCamera.CopyFrom(mapCamera);
        tilesCamera.depth = mapCamera.depth - 1;
        tilesCamera.cullingMask = (originalMask | (1 << tilesLayer)) & ~(1 << splatsLayer);
#if USE_HDRP_PACKAGE
        if (mapCamera.TryGetComponent<HDAdditionalCameraData>(out var hdCamera))
        {
            hdCamera.CopyTo(cameraObject.AddComponent<HDAdditionalCameraData>());
        }
#endif
        SetVisible(comparisonVisible);
    }

    public void SetVisible(bool visible)
    {
        comparisonVisible = visible;
        if (tilesCamera)
        {
            tilesCamera.enabled = visible && isActiveAndEnabled;
            tilesImage.enabled = tilesCamera.enabled;
            mapCamera.cullingMask = (originalMask | (1 << splatsLayer)) & ~(1 << tilesLayer);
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
    }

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
            if (mesh.gameObject.layer == tilesLayer)
            {
                continue;
            }
            var material = mesh.sharedMaterial;
            if (material && (material.shader == litSceneNode || material.shader == unlitSceneNode))
            {
                mesh.gameObject.layer = tilesLayer;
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
            target = new RenderTexture(width, height, 24) { name = "Boston 3D Tiles View" };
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
