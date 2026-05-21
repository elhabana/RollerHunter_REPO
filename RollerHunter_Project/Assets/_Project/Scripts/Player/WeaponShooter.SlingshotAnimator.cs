using UnityEngine;

public partial class WeaponShooter
{
    private const string DefaultSlingshotScalerName = "TirachinasScaler";
    private const string DefaultSlingshotAimParameterName = "IsAiming";

    [Header("Slingshot Animation")]
    [SerializeField] private Animator slingshotAnimator;
    [SerializeField] private string slingshotScalerName = DefaultSlingshotScalerName;
    [SerializeField] private string slingshotAimParameterName = DefaultSlingshotAimParameterName;

    private int slingshotAimParameterHash;
    private bool lastSlingshotAnimatorAiming;

    private void InitializeSlingshotAnimator()
    {
        slingshotAimParameterHash = Animator.StringToHash(
            string.IsNullOrWhiteSpace(slingshotAimParameterName)
                ? DefaultSlingshotAimParameterName
                : slingshotAimParameterName
        );

        if (slingshotAnimator == null)
        {
            slingshotAnimator = FindSlingshotAnimator();
        }

        ConfigureSlingshotAnimator();
        UpdateSlingshotAnimatorAiming(true);
    }

    private void UpdateSlingshotAnimatorAiming(bool force)
    {
        if (slingshotAnimator == null)
        {
            slingshotAnimator = FindSlingshotAnimator();
        }

        if (slingshotAnimator == null)
            return;

        ConfigureSlingshotAnimator();

        if (!force && lastSlingshotAnimatorAiming == isAiming)
            return;

        lastSlingshotAnimatorAiming = isAiming;
        slingshotAnimator.SetBool(slingshotAimParameterHash, isAiming);
    }

    private void ConfigureSlingshotAnimator()
    {
        if (slingshotAnimator == null)
            return;

        slingshotAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        slingshotAnimator.applyRootMotion = false;
    }

    private Animator FindSlingshotAnimator()
    {
        Transform searchRoot = transform.root != null ? transform.root : transform;
        Transform[] children = searchRoot.GetComponentsInChildren<Transform>(true);
        string targetName = string.IsNullOrWhiteSpace(slingshotScalerName)
            ? DefaultSlingshotScalerName
            : slingshotScalerName;

        for (int i = 0; i < children.Length; i++)
        {
            Transform child = children[i];

            if (child != null && child.name == targetName)
            {
                Animator animator = child.GetComponentInChildren<Animator>(true);

                if (animator != null)
                {
                    return animator;
                }
            }
        }

        Transform[] sceneTransforms = Object.FindObjectsByType<Transform>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        for (int i = 0; i < sceneTransforms.Length; i++)
        {
            Transform child = sceneTransforms[i];

            if (child != null && child.name == targetName)
            {
                Animator animator = child.GetComponentInChildren<Animator>(true);

                if (animator != null)
                {
                    return animator;
                }
            }
        }

        return null;
    }
}
