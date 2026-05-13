using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardScrollViewUI : MonoBehaviour
{
    private const string DefaultPrefabLibraryResourceName = "LeaderboardPrefabLibrary";
    private const float ItemPreferredWidth = 870f;
    private const float ItemPreferredHeight = 50f;

    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private LeaderboardEntryItemUI entryPrefab;
    [SerializeField] private bool refreshOnEnable = true;

    private void Awake()
    {
        ResolveContentRoot();
    }

    private void OnEnable()
    {
        if (refreshOnEnable)
        {
            Refresh();
        }
    }

    public void Refresh()
    {
        ResolveContentRoot();

        if (contentRoot == null)
        {
            Debug.LogWarning("LeaderboardScrollViewUI no encuentra el Content del Scroll View.", this);
            return;
        }

        ClearContent();
        EnsureContentLayout();
        ResolveEntryPrefab();

        ScoreData data = LeaderboardStorage.Load();

        for (int i = 0; i < data.scores.Count; i++)
        {
            LeaderboardEntryItemUI item = CreateItem();
            item.Configure(i + 1, data.scores[i]);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
    }

    private LeaderboardEntryItemUI CreateItem()
    {
        ResolveEntryPrefab();

        if (entryPrefab != null)
        {
            LeaderboardEntryItemUI createdItem = Instantiate(entryPrefab, contentRoot);
            PrepareItemForLayout(createdItem);
            return createdItem;
        }

        GameObject row = new GameObject("ScoreEntryItem", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.transform.SetParent(contentRoot, false);

        Image background = row.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.35f);

        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = false;
        layout.spacing = 12f;
        layout.padding = new RectOffset(12, 12, 4, 4);

        LayoutElement rowLayout = row.GetComponent<LayoutElement>();
        rowLayout.minHeight = 42f;
        rowLayout.preferredHeight = 48f;

        LeaderboardEntryItemUI item = row.AddComponent<LeaderboardEntryItemUI>();
        TextMeshProUGUI rank = CreateText("Rank", row.transform, 55f, TextAlignmentOptions.Center);
        TextMeshProUGUI playerName = CreateText("PlayerName", row.transform, 150f, TextAlignmentOptions.Left);
        TextMeshProUGUI score = CreateText("Score", row.transform, 115f, TextAlignmentOptions.Right);
        TextMeshProUGUI kills = CreateText("Kills", row.transform, 95f, TextAlignmentOptions.Right);
        TextMeshProUGUI wave = CreateText("Wave", row.transform, 95f, TextAlignmentOptions.Right);

        item.AssignGeneratedFields(rank, playerName, score, kills, wave);
        return item;
    }

    private TextMeshProUGUI CreateText(string objectName, Transform parent, float preferredWidth, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.alignment = alignment;
        text.color = Color.white;
        text.fontSize = 22f;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;

        LayoutElement layoutElement = textObject.GetComponent<LayoutElement>();
        layoutElement.preferredWidth = preferredWidth;
        layoutElement.minWidth = Mathf.Min(preferredWidth, 60f);
        layoutElement.flexibleWidth = objectName == "PlayerName" ? 1f : 0f;

        return text;
    }

    private void ClearContent()
    {
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = contentRoot.GetChild(i);

            if (Application.isPlaying)
            {
                Destroy(child.gameObject);
            }
            else
            {
                DestroyImmediate(child.gameObject);
            }
        }
    }

    private void EnsureContentLayout()
    {
        VerticalLayoutGroup verticalLayout = contentRoot.GetComponent<VerticalLayoutGroup>();

        if (verticalLayout == null)
        {
            verticalLayout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        }

        verticalLayout.childAlignment = TextAnchor.UpperCenter;
        verticalLayout.childControlHeight = true;
        verticalLayout.childControlWidth = true;
        verticalLayout.childForceExpandHeight = false;
        verticalLayout.childForceExpandWidth = true;
        verticalLayout.spacing = 6f;
        verticalLayout.padding = new RectOffset(8, 8, 8, 8);

        ContentSizeFitter sizeFitter = contentRoot.GetComponent<ContentSizeFitter>();

        if (sizeFitter == null)
        {
            sizeFitter = contentRoot.gameObject.AddComponent<ContentSizeFitter>();
        }

        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void PrepareItemForLayout(LeaderboardEntryItemUI item)
    {
        if (item == null)
            return;

        RectTransform itemRectTransform = item.GetComponent<RectTransform>();

        if (itemRectTransform != null)
        {
            itemRectTransform.localScale = Vector3.one;
            itemRectTransform.localRotation = Quaternion.identity;
            itemRectTransform.anchorMin = new Vector2(0f, 1f);
            itemRectTransform.anchorMax = new Vector2(1f, 1f);
            itemRectTransform.pivot = new Vector2(0.5f, 1f);
            itemRectTransform.anchoredPosition = Vector2.zero;
            itemRectTransform.sizeDelta = new Vector2(0f, ItemPreferredHeight);
        }

        LayoutElement layoutElement = item.GetComponent<LayoutElement>();

        if (layoutElement == null)
        {
            layoutElement = item.gameObject.AddComponent<LayoutElement>();
        }

        layoutElement.minHeight = ItemPreferredHeight;
        layoutElement.preferredHeight = ItemPreferredHeight;
        layoutElement.flexibleHeight = 0f;
        layoutElement.preferredWidth = ItemPreferredWidth;
    }

    private void ResolveContentRoot()
    {
        if (contentRoot != null)
            return;

        ScrollRect scrollRect = GetComponentInChildren<ScrollRect>(true) ??
            GetComponentInParent<ScrollRect>() ??
            FindFirstObjectByType<ScrollRect>(FindObjectsInactive.Include);

        if (scrollRect != null && scrollRect.content != null)
        {
            contentRoot = scrollRect.content;
            return;
        }

        Transform contentTransform = FindChildByName(transform.root, "Content");

        if (contentTransform != null)
        {
            contentRoot = contentTransform as RectTransform;
        }
    }

    private void ResolveEntryPrefab()
    {
        if (entryPrefab != null)
            return;

        LeaderboardPrefabLibrary prefabLibrary = Resources.Load<LeaderboardPrefabLibrary>(DefaultPrefabLibraryResourceName);

        if (prefabLibrary != null)
        {
            entryPrefab = prefabLibrary.EntryPrefab;
        }
    }

    private Transform FindChildByName(Transform root, string childName)
    {
        if (root == null)
            return null;

        if (root.name == childName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform result = FindChildByName(root.GetChild(i), childName);

            if (result != null)
                return result;
        }

        return null;
    }
}
