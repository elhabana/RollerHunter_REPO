using UnityEngine;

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
    private bool? lastAutoAimCrosshairState;

    private void Awake()
    {
        SetupCurrentWeapon();
        ResolveCrosshairReferences();
    }

    private void Update()
    {
        if (IsLoadingScreenVisible())
        {
            HideCrosshairsForLoading();
            return;
        }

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
            crosshairCanvasRoot = GameplayReferenceCache.FindRectTransformByName("UIPlayer", transform.root);
        }

        if (freeCrosshair == null)
        {
            freeCrosshair = GameplayReferenceCache.FindRectTransformByName("Crosshair", crosshairCanvasRoot != null ? crosshairCanvasRoot : transform.root);
        }

        if (autoAimCrosshair == null)
        {
            autoAimCrosshair = GameplayReferenceCache.FindRectTransformByName("CrosshairAutoAim", crosshairCanvasRoot != null ? crosshairCanvasRoot : transform.root);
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

        if (lastAutoAimCrosshairState != shouldUseAutoAimCrosshair)
        {
            if (freeCrosshair != null)
            {
                freeCrosshair.gameObject.SetActive(!shouldUseAutoAimCrosshair);
            }

            if (autoAimCrosshair != null)
            {
                autoAimCrosshair.gameObject.SetActive(shouldUseAutoAimCrosshair);
            }

            lastAutoAimCrosshairState = shouldUseAutoAimCrosshair;
        }

        if (autoAimCrosshair == null)
            return;

        if (!shouldUseAutoAimCrosshair)
            return;

        Vector3 screenPoint = currentCamera.WorldToScreenPoint(currentWeapon.CurrentAutoAimPoint);

        if (screenPoint.z <= 0f)
        {
            autoAimCrosshair.gameObject.SetActive(false);
            lastAutoAimCrosshairState = false;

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

    private void HideCrosshairsForLoading()
    {
        ResolveCrosshairReferences();

        if (freeCrosshair != null && freeCrosshair.gameObject.activeSelf)
        {
            freeCrosshair.gameObject.SetActive(false);
        }

        if (autoAimCrosshair != null && autoAimCrosshair.gameObject.activeSelf)
        {
            autoAimCrosshair.gameObject.SetActive(false);
        }

        lastAutoAimCrosshairState = null;
    }

    private bool IsLoadingScreenVisible()
    {
        return UILoading.IsAnyVisible;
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
