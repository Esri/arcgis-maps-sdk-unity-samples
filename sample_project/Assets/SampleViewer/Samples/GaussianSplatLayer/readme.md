# Compare Gaussian splats with other 3D layers

## How to use the sample

On desktop, open **SampleViewer**, enter Play mode, supply your ArcGIS API key, and choose **Samples > Gaussian splat layer**. Click the ArcGIS logo in the upper left to reopen the menu without leaving the comparison.

You can also open **GaussianSplatLayer** directly, configure the ArcGIS map's authentication for the basemap and elevation services, and enter Play mode. In this case, clicking the logo leaves the standalone scene and opens **SampleViewer**. The sample uses the Gaussian splat budget API in ArcGIS Maps SDK for Unity 2.5.

Drag the purple divider to compare the two layers from the same camera. Both sides are labeled until you start dragging. Open the gear and choose **Scene** to switch locations; selecting a scene restores the starting split and shows its labels again. Boston is the starting view. The public comparison layers are:

| Scene | Left of divider | Right of divider |
|---|---|---|
| Downtown Boston | [3D Tiles](https://www.arcgis.com/home/item.html?id=1e4d88a748ee4fe989f8e45e52fdf75d) | [Gaussian splats](https://www.arcgis.com/home/item.html?id=9c3cef8c4d9545be83574365d4f929d8) |
| Esri Building E, Redlands (construction, September 19, 2019) | [Point cloud](https://www.arcgis.com/home/item.html?id=fd915418c2544e77a42826ee3b492f8a) | [Gaussian splats](https://www.arcgis.com/home/item.html?id=5cd49045be9a4a28a46ea74ce268a4d2) |
| Zürich | [Integrated mesh](https://www.arcgis.com/home/item.html?id=a927cc77d79141a0a8026f8a07a96b57) | [Gaussian splats](https://www.arcgis.com/home/item.html?id=34215399d6f346f3a2328fa243c87fd7) |
| Stuttgart | [4 cm integrated mesh](https://www.arcgis.com/home/item.html?id=d2df22cca94144488b0fe0e21d26ada9) | [Gaussian splats](https://www.arcgis.com/home/item.html?id=9220ac489a604e7eba02ffe4f6d40f84) |
| Denver, Empower Field at Mile High | [2020 USGS 3DEP / DRCOG stadium LiDAR](https://www.arcgis.com/home/item.html?id=ea9bbc1b7de7459493b6bd21060fe47d) | [Gaussian splats](https://www.arcgis.com/home/item.html?id=a1edea97b7be4324b32bff4619595978) |
| Portcoast Industrial Facility, Vietnam | [Portcoast Industrial Zone integrated mesh](https://www.arcgis.com/home/item.html?id=7ed4b26defdc4143b2a0629751224e9d) | [Gaussian splats](https://www.arcgis.com/home/item.html?id=d271ecae011d4fc29bb5dab1b55884a9) |

Drag **Splat Budget Factor** to preview the number and release to apply it. Arrow keys apply each step immediately. Turn off **Enable Comparison Slider** for a full-width splat view at the selected location. The instructions banner slides in from the right using the Measure sample's animation. Click **×** or open settings to slide it out; the information button toggles it.

A single draw status circle appears in the center of the right pane while the shared map view is drawing. It stays centered as you drag the divider and is centered on the full view when comparison is off. It is controlled by `DisplayDrawStatusCreator` from the SDK's **Display Draw Status** sample. A cached location may show no circle.
