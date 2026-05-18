using UnityEngine;

using UnityEngine.UI;

public class PlayerCombat : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform weaponHolder;
    [SerializeField] private RectTransform freeCrosshair;
    [SerializeField] private RectTransform autoAimCrosshair;
    [SerializeField] private RectTransform crosshairCanvasRoot;

    private WeaponShooter currentWeapon;
    private Camera currentCamera;
    private bool ignoreFirstLeftClick = true;
    private bool hasWarnedMissingReferences;

    private void Awake()
    {
        SetupCurrentWeapon();
        ResolveCrosshairReferences();
    }

    private void Update()
    {
        HandleCombatInput();
        UpdateCrosshairState();
    }

    private void SetupCurrentWeapon()
    {
        if (weaponHolder == null)
            return;

        currentWeapon = weaponHolder.GetComponentInChildren<WeaponShooter>();

        if (currentWeapon != null)
        {
            currentCamera = currentWeapon.PlayerCamera != null ? currentWeapon.PlayerCamera : GameplayReferenceCache.GetActiveCamera();
        }
    }

    private void ResolveCrosshairReferences()
    {
        if (crosshairCanvasRoot == null)
        {
            crosshairCanvasRoot = FindRectTransformByName("UIPlayer", true);
        }

        if (freeCrosshair == null)
        {
            freeCrosshair = FindRectTransformByName("Crosshair", false);
        }

        if (autoAimCrosshair == null)
        {
            autoAimCrosshair = FindRectTransformByName("CrosshairAutoAim", false);
        }

        WarnIfReferencesAreMissing();
    }

    private void HandleCombatInput()
    {
        if (currentWeapon == null)
            return;

        currentWeapon.SetAiming(Input.GetMouseButton(1));

        if (Input.GetMouseButtonDown(0))
        {
            if (ignoreFirstLeftClick)
            {
                ignoreFirstLeftClick = false;
                return;
            }

            currentWeapon.TryShoot();
        }
    }

    private void UpdateCrosshairState()
    {
        if (currentWeapon == null)
            return;

        bool shouldUseAutoAimCrosshair = currentWeapon.HasAutoAimTarget && currentCamera != null;

        if (freeCrosshair != null)
        {
            freeCrosshair.gameObject.SetActive(!shouldUseAutoAimCrosshair);
        }

        if (autoAimCrosshair == null)
            return;

        autoAimCrosshair.gameObject.SetActive(shouldUseAutoAimCrosshair);

        if (!shouldUseAutoAimCrosshair)
            return;

        Vector3 screenPoint = currentCamera.WorldToScreenPoint(currentWeapon.CurrentAutoAimPoint);

        if (screenPoint.z <= 0f)
        {
            autoAimCrosshair.gameObject.SetActive(false);

            if (freeCrosshair != null)
            {
                freeCrosshair.gameObject.SetActive(true);
            }

            return;
        }

        if (crosshairCanvasRoot != null &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                crosshairCanvasRoot,
                screenPoint,
                null,
                out Vector2 localPoint))
        {
            autoAimCrosshair.anchoredPosition = localPoint;
        }
    }

    private RectTransform FindRectTransformByName(string objectName, bool preferCanvasRoot)
    {
        RectTransform localMatch = FindRectTransformInHierarchy(transform.root, objectName);

        if (localMatch != null)
        {
            return localMatch;
        }

        if (preferCanvasRoot)
        {
            Canvas[] canvases = FindObjectsByType<Canvas>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            for (int i = 0; i < canvases.Length; i++)
            {
                RectTransform canvasMatch = FindRectTransformInHierarchy(canvases[i].transform, objectName);

                if (canvasMatch != null)
                {
                    return canvasMatch;
                }
            }
        }

        RectTransform[] rectTransforms = FindObjectsByType<RectTransform>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        for (int i = 0; i < rectTransforms.Length; i++)
        {
            if (rectTransforms[i] != null && rectTransforms[i].name == objectName)
            {
                return rectTransforms[i];
            }
        }

        return null;
    }

    private RectTransform FindRectTransformInHierarchy(Transform root, string objectName)
    {
        if (root == null)
            return null;

        RectTransform[] rectTransforms = root.GetComponentsInChildren<RectTransform>(true);

        for (int i = 0; i < rectTransforms.Length; i++)
        {
            if (rectTransforms[i] != null && rectTransforms[i].name == objectName)
            {
                return rectTransforms[i];
            }
        }

        return null;
    }

    private void WarnIfReferencesAreMissing()
    {
        if (hasWarnedMissingReferences)
            return;

        if (currentWeapon != null && crosshairCanvasRoot != null && freeCrosshair != null && autoAimCrosshair != null)
            return;

        Debug.LogWarning(
            "PlayerCombat tiene referencias sin asignar. Revisa weaponHolder, UIPlayer, Crosshair y CrosshairAutoAim en el inspector.",
            this
        );
        hasWarnedMissingReferences = true;
    }
}
