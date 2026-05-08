using UnityEngine;
using UnityEngine.UI;

public class MainMenuBackgroundCarousel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image targetImage;
    [SerializeField] private Image overlayImage;

    [Header("Slides")]
    [SerializeField] private Sprite[] slides;
    [SerializeField] private float changeInterval = 4f;
    [SerializeField] private float fadeDuration = 0.6f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool preserveAspect = true;
    [SerializeField] private bool randomizeStartImage;

    private int currentIndex;
    private int pendingIndex = -1;
    private float timer;
    private float fadeProgress;
    private float visibleAlpha = 1f;
    private bool isCrossfading;

    private void Awake()
    {
        if (targetImage == null)
        {
            targetImage = GetComponent<Image>();
        }

        if (targetImage != null)
        {
            visibleAlpha = targetImage.color.a;
        }

        if (overlayImage != null)
        {
            overlayImage.preserveAspect = preserveAspect;
            SetImageAlpha(overlayImage, 0f);
        }

        if (randomizeStartImage && slides != null && slides.Length > 0)
        {
            currentIndex = Random.Range(0, slides.Length);
        }

        ApplyCurrentSlide();
        SetImageAlpha(targetImage, visibleAlpha);
        timer = changeInterval;
    }

    private void Update()
    {
        if (isCrossfading)
        {
            UpdateCrossfade();
            return;
        }

        if (slides == null || slides.Length <= 1 || changeInterval <= 0f)
            return;

        timer -= Time.unscaledDeltaTime;

        if (timer > 0f)
            return;

        QueueSlide(GetNextIndex());
    }

    public void ShowNext()
    {
        if (slides == null || slides.Length == 0)
            return;

        QueueSlide(GetNextIndex(), true);
    }

    public void ShowPrevious()
    {
        if (slides == null || slides.Length == 0)
            return;

        QueueSlide(GetPreviousIndex(), true);
    }

    public void SetSlide(int index)
    {
        if (slides == null || slides.Length == 0)
            return;

        QueueSlide(Mathf.Clamp(index, 0, slides.Length - 1), true);
    }

    private void ApplyCurrentSlide()
    {
        if (targetImage == null || slides == null || slides.Length == 0)
            return;

        currentIndex = Mathf.Clamp(currentIndex, 0, slides.Length - 1);
        targetImage.sprite = slides[currentIndex];
        targetImage.preserveAspect = preserveAspect;
    }

    private void QueueSlide(int nextIndex, bool restartTimer = false)
    {
        if (slides == null || slides.Length == 0)
            return;

        nextIndex = Mathf.Clamp(nextIndex, 0, slides.Length - 1);

        if (nextIndex == currentIndex)
        {
            if (restartTimer)
            {
                RestartTimer();
            }

            return;
        }

        pendingIndex = nextIndex;

        if (targetImage == null)
        {
            currentIndex = pendingIndex;
            pendingIndex = -1;
            ApplyCurrentSlide();
            SetImageAlpha(targetImage, visibleAlpha);
            RestartTimer();
            return;
        }

        if (overlayImage == null || fadeDuration <= 0f)
        {
            currentIndex = pendingIndex;
            pendingIndex = -1;
            ApplyCurrentSlide();
            SetImageAlpha(targetImage, visibleAlpha);
            RestartTimer();
            return;
        }

        overlayImage.sprite = slides[pendingIndex];
        overlayImage.preserveAspect = preserveAspect;
        fadeProgress = 0f;
        isCrossfading = true;
        SetImageAlpha(targetImage, visibleAlpha);
        SetImageAlpha(overlayImage, 0f);
    }

    private int GetNextIndex()
    {
        if (slides == null || slides.Length == 0)
            return 0;

        if (currentIndex >= slides.Length - 1)
            return loop ? 0 : currentIndex;

        return currentIndex + 1;
    }

    private int GetPreviousIndex()
    {
        if (slides == null || slides.Length == 0)
            return 0;

        if (currentIndex <= 0)
            return loop ? slides.Length - 1 : 0;

        return currentIndex - 1;
    }

    private void UpdateCrossfade()
    {
        if (targetImage == null || overlayImage == null || pendingIndex < 0)
        {
            isCrossfading = false;
            pendingIndex = -1;
            SetImageAlpha(targetImage, visibleAlpha);
            SetImageAlpha(overlayImage, 0f);
            return;
        }

        fadeProgress += Time.unscaledDeltaTime / fadeDuration;
        float t = Mathf.Clamp01(fadeProgress);

        SetImageAlpha(targetImage, Mathf.Lerp(visibleAlpha, 0f, t));
        SetImageAlpha(overlayImage, Mathf.Lerp(0f, visibleAlpha, t));

        if (t < 1f)
            return;

        currentIndex = pendingIndex;
        pendingIndex = -1;
        targetImage.sprite = overlayImage.sprite;
        targetImage.preserveAspect = preserveAspect;
        SetImageAlpha(targetImage, visibleAlpha);
        SetImageAlpha(overlayImage, 0f);
        isCrossfading = false;
        RestartTimer();
    }

    private void SetImageAlpha(Image image, float alpha)
    {
        if (image == null)
            return;

        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    private void RestartTimer()
    {
        timer = changeInterval;
    }
}
