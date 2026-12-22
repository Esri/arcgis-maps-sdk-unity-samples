// Copyright 2022 Esri.
//
// Licensed under the Apache License, Version 2.0 (the "License"); you may not use this file except in compliance with the License.
// You may obtain a copy of the License at: http://www.apache.org/licenses/LICENSE-2.0
//

using Esri.ArcGISMapsSDK.Components;
using Esri.ArcGISMapsSDK.Utils;
using Esri.HPFramework;
using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SampleSwitcher : MonoBehaviour
{
    [SerializeField] private string apiKey;
    [SerializeField] private TextMeshProUGUI apiKeyInputField;
    [SerializeField] private GameObject notificationMenu;
    [SerializeField] private GameObject warning;

    private Animator animator;
    private string currentSceneName;
    private string nextSceneName;
    private string projectAPIKey;
#if USE_HDRP_PACKAGE
    private bool isHDRP = true;
#else
    private bool isHDRP;
#endif

    public GameObject MenuVideo;
    public Button ExitButton;
    public Camera cam;
    public Button[] sceneButtons;
    public Button HDRPButton;
    public Button URPButton;

    private void Start()
    {
        animator = notificationMenu.GetComponent<Animator>();
        cam.enabled = true;

        Invoke(nameof(SlideNotification), 2.0f);

        if (!string.IsNullOrEmpty(apiKey))
        {
            CheckAPIKey(apiKey);
        }
        else
        {
            projectAPIKey = ArcGISProjectSettingsAsset.Instance.APIKey;
            CheckAPIKey(projectAPIKey);
        }

        ExitButton.onClick.AddListener(delegate
        {
            DoExitGame();
        });

        SceneManager.sceneLoaded += (s, e) =>
        {
            ApplyApiKey();
        };

#if (UNITY_ANDROID || UNITY_IOS || UNITY_WSA)
        isHDRP = false;
#endif
#if !USE_HDRP_PACKAGE
        HDRPButton.gameObject.SetActive(false);
#endif
        SetPipeline();
    }

    private void ApplyApiKey()
    {
        // API scripts handle api key differently than mapcomponent.
        var apiMapCreator = FindAnyObjectByType<APIMapCreator>();
        var viewShedMapCreator = FindAnyObjectByType<ViewshedMap>();

        if (apiMapCreator != null && string.IsNullOrEmpty(apiMapCreator.APIKey))
        {
            apiMapCreator.APIKey = apiKey;
            return;
        }
        else if (viewShedMapCreator != null && string.IsNullOrEmpty(viewShedMapCreator.APIKey))
        {
            viewShedMapCreator.APIKey = apiKey;
            return;
        }

#if UNITY_6000_5_OR_NEWER
        var mapComponents = FindObjectsByType<ArcGISMapComponent>();
#else
        var mapComponents = FindObjectsByType<ArcGISMapComponent>(FindObjectsSortMode.None);
#endif

        if (mapComponents.Count() == 1)
        {
            if (mapComponents[0].APIKey == "")
            {
                mapComponents[0].APIKey = apiKey;
            }
        }
        else
        {
            foreach (var mapComponent in mapComponents)
            {
                if (mapComponent.APIKey == "")
                {
                    mapComponent.APIKey = apiKey;
                }
            }
        }
    }

    private void AddScene()
    {
        currentSceneName = nextSceneName;

        //The scene must also be added to the build settings list of scenes
        SceneManager.LoadSceneAsync(currentSceneName, new LoadSceneParameters(LoadSceneMode.Additive));
    }

    //The ArcGISMapView object gets instantiated in our scenes and that results in the object living in the SampleViewer scene,
    //not the scene we loaded. To work around this we need to remove it before loading the next scene
    private void RemoveArcGISMapView()
    {
        var activeScene = SceneManager.GetActiveScene();
        var rootGOs = activeScene.GetRootGameObjects();
        foreach (var rootGO in rootGOs)
        {
            var hpRoot = rootGO.GetComponent<HPRoot>();
            if (hpRoot != null)
            {
                Destroy(rootGO);
            }
        }
    }

    // Delay pop-up notification
    private void SlideNotification()
    {
        //Play notification menu animation.
        animator.Play("NotificationAnim");
    }

    private void EnableDisableSceneButtons(bool enable)
    {
        foreach (Button btn in sceneButtons)
        {
            btn.interactable = enable;

#if !USE_HDRP_PACKAGE || UNITY_ANDROID || UNITY_IOS
            if (btn.gameObject.GetComponent<DisableSampleButtonsForURP>() || btn.gameObject.GetComponent<DisableSampleButtonForMobile>())
            {
                btn.interactable = false;
            }
#endif
        }
    }

    //Exits the Sample Viewer App
    private void DoExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void CheckAPIKey(string value)
    {
        apiKey = value;
        var keyEmpty = string.IsNullOrEmpty(apiKey);
        apiKeyInputField.text = keyEmpty ? "Enter your API key here..." : apiKey;
        warning?.gameObject?.SetActive(keyEmpty);
        EnableDisableSceneButtons(!keyEmpty);
    }

    public void SetNextSceneName(string text)
    {
        nextSceneName = text;
    }

    // Switch scenes with button click
    private void LoadNextScene()
    {
        var sceneLoadedCount = SceneManager.sceneCount;

        // If no async scene is running, then just load an async scene
        if (sceneLoadedCount == 1)
        {
            AddScene();
        }
        else if (sceneLoadedCount == 2)
        {
            // Change scene
            var doneUnloadingOperation = SceneManager.UnloadSceneAsync(currentSceneName);
            doneUnloadingOperation.completed += (AsyncOperation Operation) =>
            {
                RemoveArcGISMapView();

                AddScene();
            };
        }
    }

    // Keep scene buttons pressed after selection
    public void OnSceneButtonClicked(Button clickedButton)
    {
        int btnIndex = Array.IndexOf(sceneButtons, clickedButton);

        if (btnIndex == -1)
        {
            return;
        }

        EnableDisableSceneButtons(true);

        clickedButton.interactable = false;

        URPButton.gameObject.SetActive(true);
#if USE_HDRP_PACKAGE
        HDRPButton.gameObject.SetActive(true);
#else
        HDRPButton.gameObject.SetActive(false);
#endif

        if (clickedButton.gameObject.GetComponent<DisableSampleButtonsForURP>())
        {
            URPButton.gameObject.SetActive(false);
            isHDRP = true;
            SetPipeline();
        }

        MenuVideo.GetComponent<UnityEngine.Video.VideoPlayer>().Stop();
        MenuVideo.gameObject.SetActive(false);

        cam.enabled = false;

        if (IsInvoking(nameof(SlideNotification)))
        {
            CancelInvoke(nameof(SlideNotification));
        }
        else
        {
            animator.Play("NotificationAnim_Close");
        }

        LoadNextScene();
    }

    #region RenderingPipeline

    // Keep pipeline buttons pressed after selection
    public void OnPipelineButtonClicked(Button clickedButton)
    {
        isHDRP = clickedButton.Equals(HDRPButton);
        StartCoroutine(PipelineChanged());
    }

    private IEnumerator PipelineChanged()
    {
        var sky = FindAnyObjectByType<ArcGISSkyRepositionComponent>();
        if (sky != null)
        {
            DestroyImmediate(sky.gameObject);
        }

        yield return null;

        SetPipeline();

        LoadNextScene();

        EnableDisablePipelineButtons();
    }

    private void SetPipeline()
    {
#if !USE_HDRP_PACKAGE
        isHDRP = false;
#endif
        var pipelineString = isHDRP ? "HDRP" : "URP";
        var assetPath = $"SampleGraphicSettings/Sample{pipelineString}ipeline";
        RenderPipelineAsset pipeline = Resources.Load<RenderPipelineAsset>(assetPath);
        GraphicsSettings.defaultRenderPipeline = pipeline;
    }

    private void EnableDisablePipelineButtons()
    {
        HDRPButton.interactable = !isHDRP;
        URPButton.interactable = isHDRP;
    }

    #endregion RenderingPipeline
}