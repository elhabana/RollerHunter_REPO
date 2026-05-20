using System.Collections;
using UnityEngine;

public partial class DefendableBuilding
{
    public IEnumerator WarmupAsync(int markerCount = 1, int budgetPerFrame = 1)
    {
        yield return RuntimeAudioPreloader.LoadAsync(destroySound);

        if (roundMarkerVfxPrefab != null)
        {
            yield return RuntimeVfxUtility.WarmupAsync(roundMarkerVfxPrefab, markerCount, budgetPerFrame);
        }
    }

    public void PlayRoundMarkerVfx()
    {
        if (roundMarkerVfxPrefab == null)
            return;

        StopRoundMarkerVfx();

        Vector3 spawnPosition = transform.position + roundMarkerOffset;
        Quaternion spawnRotation = useBuildingRotationForMarker ? transform.rotation : Quaternion.identity;

        activeMarkerInstance = RuntimePrefabPool.Spawn(roundMarkerVfxPrefab, spawnPosition, spawnRotation);

        if (activeMarkerInstance == null)
            return;

        BuildingMarkerPulse pulse = activeMarkerInstance.GetComponent<BuildingMarkerPulse>();

        if (pulse == null)
        {
            pulse = activeMarkerInstance.AddComponent<BuildingMarkerPulse>();
        }

        pulse.Configure(markerMinAlpha, markerMaxAlpha, markerPulseSpeed, markerUsesUnscaledTime);
        pulse.RestartParticles();
    }

    public void StopRoundMarkerVfx()
    {
        if (activeMarkerInstance == null)
            return;

        RuntimeVfxUtility.ReleaseOrDestroy(activeMarkerInstance, 0f);
        activeMarkerInstance = null;
    }

    private void RestartDestroyedVfxParticles(GameObject vfxInstance)
    {
        if (vfxInstance == null)
            return;

        RuntimeVfxUtility.RestartParticles(vfxInstance);
    }

    private void SetDestroyedStateVfxActive(bool isActive)
    {
        if (destroyedStateVfxObject == null)
            return;

        if (isActive)
        {
            if (!destroyedStateVfxObject.activeSelf)
            {
                destroyedStateVfxObject.SetActive(true);
                PlayDestroyedLoop();
            }

            RestartDestroyedVfxParticles(destroyedStateVfxObject);
            return;
        }

        if (destroyedStateVfxObject.activeSelf)
        {
            destroyedStateVfxObject.SetActive(false);
        }

        StopDestroyedLoop();
    }

    private void PlayDestroyedLoop()
    {
        if (audioSource == null || destroySound == null)
            return;

        audioSource.loop = true;
        audioSource.volume = destroySoundVolume;

        if (audioSource.clip != destroySound)
        {
            audioSource.clip = destroySound;
        }

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    private void StopDestroyedLoop()
    {
        if (audioSource == null)
            return;

        if (audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        if (audioSource.clip == destroySound)
        {
            audioSource.clip = null;
        }
    }
}
