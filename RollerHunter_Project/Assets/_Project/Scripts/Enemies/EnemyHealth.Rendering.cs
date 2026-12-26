using UnityEngine;
using UnityEngine.Rendering;

public partial class EnemyHealth
{
    private void ApplyRuntimeRenderingOptimizations(GameObject owningEnemyObject)
    {
        if (owningEnemyObject == null || appliedRuntimeRenderingOptimizations)
            return;

        if (disableRuntimeShadows)
        {
            Renderer[] renderers = owningEnemyObject.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        if (cullOffscreenAnimators)
        {
            Animator[] animators = owningEnemyObject.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                animators[i].cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
        }

        appliedRuntimeRenderingOptimizations = true;
    }
}
