using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class RuntimeVfxUtility
{
    private static readonly List<ParticleSystem> ParticleSystems = new List<ParticleSystem>(16);
    private static readonly List<Animator> Animators = new List<Animator>(8);

    public static IEnumerator WarmupAsync(GameObject prefab, int count, int budgetPerFrame)
    {
        yield return RuntimePrefabPool.WarmupAsync(prefab, count, budgetPerFrame);
    }

    public static void RestartParticles(GameObject instance)
    {
        RestartParticles(instance, false);
    }

    public static void RestartParticles(GameObject instance, bool forceOneShot)
    {
        if (instance == null)
            return;

        ParticleSystems.Clear();
        instance.GetComponentsInChildren(true, ParticleSystems);

        for (int i = 0; i < ParticleSystems.Count; i++)
        {
            ParticleSystem particleSystem = ParticleSystems[i];

            if (particleSystem == null)
                continue;

            if (forceOneShot)
            {
                ParticleSystem.MainModule main = particleSystem.main;
                main.loop = false;
            }

            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleSystem.Clear(true);
            particleSystem.Play(true);
        }

        ParticleSystems.Clear();
    }

    public static void ReleaseOrDestroy(GameObject instance, float lifetime)
    {
        if (instance == null)
            return;

        PooledInstance pooledInstance = instance.GetComponent<PooledInstance>();

        if (pooledInstance != null)
        {
            if (lifetime <= 0f)
            {
                pooledInstance.ReleaseNow();
            }
            else
            {
                pooledInstance.ScheduleRelease(lifetime);
            }

            return;
        }

        if (lifetime <= 0f)
        {
            Object.Destroy(instance);
            return;
        }

        Object.Destroy(instance, lifetime);
    }

    public static void PrepareForPool(GameObject instance)
    {
        if (instance == null)
            return;

        Animators.Clear();
        instance.GetComponentsInChildren(true, Animators);

        for (int i = 0; i < Animators.Count; i++)
        {
            Animator animator = Animators[i];

            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.Update(0f);
            }
        }

        Animators.Clear();
        StopAndClearParticles(instance);
    }

    private static void StopAndClearParticles(GameObject instance)
    {
        ParticleSystems.Clear();
        instance.GetComponentsInChildren(true, ParticleSystems);

        for (int i = 0; i < ParticleSystems.Count; i++)
        {
            ParticleSystem particleSystem = ParticleSystems[i];

            if (particleSystem == null)
                continue;

            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleSystem.Clear(true);
        }

        ParticleSystems.Clear();
    }
}
