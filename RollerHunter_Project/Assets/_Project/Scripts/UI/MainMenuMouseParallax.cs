using System;
using UnityEngine;

public class MainMenuMouseParallax : MonoBehaviour
{
    [Serializable]
    public class Layer
    {
        [SerializeField] private RectTransform target;
        [SerializeField] private Vector2 movement;
        [SerializeField] private bool useInitialPosition = true;
        [SerializeField] private bool protectEdges = true;

        [NonSerialized] private Vector2 initialPosition;
        [NonSerialized] private Vector2 initialSizeDelta;
        [NonSerialized] private Vector2 motionVariation = Vector2.one;
        [NonSerialized] private Vector2 currentVelocity;
        [NonSerialized] private bool initialized;

        public void Initialize(float randomMovementVariation)
        {
            if (target == null)
                return;

            if (!initialized)
            {
                initialPosition = target.anchoredPosition;
                initialSizeDelta = target.sizeDelta;
                initialized = true;
            }
            else if (useInitialPosition)
            {
                target.anchoredPosition = initialPosition;
                target.sizeDelta = initialSizeDelta;
            }

            if (protectEdges)
            {
                Vector2 overscan = new Vector2(Mathf.Abs(movement.x), Mathf.Abs(movement.y)) * 2f;
                target.sizeDelta = initialSizeDelta + overscan;
            }

            motionVariation = GetRandomMotionVariation(randomMovementVariation);
            currentVelocity = Vector2.zero;
        }

        public void UpdatePosition(Vector2 direction, float smoothTime)
        {
            if (target == null)
                return;

            Vector2 variedMovement = Vector2.Scale(movement, motionVariation);
            Vector2 targetPosition = initialPosition + Vector2.Scale(direction, variedMovement);

            if (smoothTime <= 0f)
            {
                target.anchoredPosition = targetPosition;
                return;
            }

            target.anchoredPosition = Vector2.SmoothDamp(
                target.anchoredPosition,
                targetPosition,
                ref currentVelocity,
                smoothTime,
                Mathf.Infinity,
                Time.unscaledDeltaTime);
        }

        public void ResetPosition()
        {
            if (target == null || !initialized)
                return;

            target.anchoredPosition = initialPosition;
            target.sizeDelta = initialSizeDelta;
            motionVariation = Vector2.one;
            currentVelocity = Vector2.zero;
        }

        private Vector2 GetRandomMotionVariation(float randomMovementVariation)
        {
            if (randomMovementVariation <= 0f)
                return Vector2.one;

            float min = Mathf.Max(0f, 1f - randomMovementVariation);
            float max = 1f + randomMovementVariation;

            return new Vector2(
                UnityEngine.Random.Range(min, max),
                UnityEngine.Random.Range(min, max));
        }
    }

    [Header("Layers")]
    [SerializeField] private Layer[] layers;

    [Header("Motion")]
    [SerializeField] private float smoothing = 8f;
    [SerializeField] private bool invertDirection = true;
    [SerializeField] private bool resetWhenMouseLeavesScreen = true;
    [SerializeField] [Range(0f, 0.5f)] private float randomMovementVariation = 0.15f;

    private void Awake()
    {
        InitializeLayers();
    }

    private void OnEnable()
    {
        InitializeLayers();
    }

    private void Update()
    {
        if (layers == null || layers.Length == 0)
            return;

        Vector2 direction = GetMouseDirection();

        if (invertDirection)
        {
            direction = -direction;
        }

        float smoothTime = smoothing > 0f ? 1f / smoothing : 0f;

        for (int i = 0; i < layers.Length; i++)
        {
            layers[i]?.UpdatePosition(direction, smoothTime);
        }
    }

    private void OnDisable()
    {
        if (layers == null)
            return;

        for (int i = 0; i < layers.Length; i++)
        {
            layers[i]?.ResetPosition();
        }
    }

    private void InitializeLayers()
    {
        if (layers == null)
            return;

        for (int i = 0; i < layers.Length; i++)
        {
            layers[i]?.Initialize(randomMovementVariation);
        }
    }

    private Vector2 GetMouseDirection()
    {
        Vector3 mousePosition = Input.mousePosition;

        if (resetWhenMouseLeavesScreen &&
            (mousePosition.x < 0f ||
             mousePosition.y < 0f ||
             mousePosition.x > Screen.width ||
             mousePosition.y > Screen.height))
        {
            return Vector2.zero;
        }

        float screenWidth = Mathf.Max(1f, Screen.width);
        float screenHeight = Mathf.Max(1f, Screen.height);

        return new Vector2(
            Mathf.Clamp((mousePosition.x / screenWidth * 2f) - 1f, -1f, 1f),
            Mathf.Clamp((mousePosition.y / screenHeight * 2f) - 1f, -1f, 1f));
    }
}
