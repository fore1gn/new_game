using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Draws this canvas through the player's camera, so the scene's post-processing (bloom, vignette,
// film grain, chromatic aberration...) applies to the UI the way it does in the Scene view. A Screen
// Space - Overlay canvas is drawn over the finished picture, after post-processing, so bloom never
// reaches it.
//
// Put this on a canvas. The player and their camera are spawned at runtime, so the canvas can't be
// pointed at the camera in the editor: this switches it to Screen Space - Camera once the camera
// exists, and again if the player is replaced. Until then the canvas draws as an overlay.
//
// It uses the last camera in the main camera's stack (the viewmodel camera, which draws the weapon),
// so the UI is drawn over the weapon. That camera's Culling Mask must include this canvas's layer.
//
// Canvases left as Screen Space - Overlay always draw on top of these, whatever their Sort Order.
// Among canvases that use this, Sort Order still decides which is on top.
[RequireComponent(typeof(Canvas))]
public class PostProcessedCanvas : MonoBehaviour
{
	Canvas _canvas;
	bool _warnedAboutLayer;

	void Awake()
	{
		_canvas = GetComponent<Canvas>();
	}

	// Checks every frame, which is cheap, because the player's camera can appear or be replaced at any time.
	void LateUpdate()
	{
		Camera current = _canvas.worldCamera;
		if (_canvas.renderMode == RenderMode.ScreenSpaceCamera && current != null && current.isActiveAndEnabled)
			return;

		Camera uiCamera = FindUICamera();
		if (uiCamera == null)
			return; // no player yet: keep drawing as an overlay

		// A camera that doesn't render this layer wouldn't draw the canvas at all, so keep it an overlay.
		if ((uiCamera.cullingMask & (1 << gameObject.layer)) == 0)
		{
			if (!_warnedAboutLayer)
				Debug.LogWarning($"PostProcessedCanvas: the camera \"{uiCamera.name}\" doesn't render the {LayerMask.LayerToName(gameObject.layer)} layer, so this canvas stays an overlay without post-processing. Add the layer to that camera's Culling Mask.", this);
			_warnedAboutLayer = true;
			return;
		}

		_canvas.renderMode = RenderMode.ScreenSpaceCamera;
		_canvas.worldCamera = uiCamera;
		// Just past the near clip plane, so nothing in the world can come in front of the UI.
		_canvas.planeDistance = uiCamera.nearClipPlane + 0.01f;
	}

	// The camera that draws last: the last active camera in the main camera's stack, or the main
	// camera itself if it has no stack.
	static Camera FindUICamera()
	{
		Camera main = Camera.main;
		if (main == null)
			return null;

		if (main.TryGetComponent(out UniversalAdditionalCameraData cameraData) && cameraData.renderType == CameraRenderType.Base)
		{
			List<Camera> stack = cameraData.cameraStack;
			for (int i = stack.Count - 1; i >= 0; i--)
			{
				if (stack[i] != null && stack[i].isActiveAndEnabled)
					return stack[i];
			}
		}
		return main;
	}
}
