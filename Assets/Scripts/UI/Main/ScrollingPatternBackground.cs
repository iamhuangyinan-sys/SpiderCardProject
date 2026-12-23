using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform), typeof(RectMask2D), typeof(CanvasGroup))]
public sealed class ScrollingPatternBackground : MonoBehaviour
{
    [SerializeField] private Sprite[] patterns;
    [SerializeField, Min(32f)] private float spacing = 240f;
    [SerializeField] private Vector2 sizeRange = new Vector2(60f, 100f);
    [SerializeField, Range(0f, 1f)] private float opacity = 0.08f;
    [SerializeField, Min(0f)] private float speed = 15f;
    [SerializeField, Range(0f, 360f)] private float directionAngle = 35f;

    private sealed class PatternItem
    {
        public Image image;
        public RectTransform rectTransform;
        public Vector2 position;
        public Vector2 jitter;
    }

    private readonly List<Sprite> availablePatterns = new List<Sprite>();
    private readonly List<PatternItem> items = new List<PatternItem>();
    private readonly System.Random random = new System.Random();
    private RectTransform viewport;
    private CanvasGroup patternGroup;
    private Rect viewportRect;
    private Rect scrollBounds;
    private bool layoutDirty = true;
    private int activeCount;

    private void Awake()
    {
        viewport = (RectTransform)transform;
        patternGroup = GetComponent<CanvasGroup>();
        patternGroup.blocksRaycasts = false;
        patternGroup.interactable = false;
    }

    private void OnValidate() => layoutDirty = true;

    private void Update()
    {
        patternGroup.alpha = opacity;
        Rect rect = viewport.rect;
        if (layoutDirty || rect != viewportRect) RebuildLayout(rect);
        if (activeCount == 0 || speed <= 0f) return;

        float radians = directionAngle * Mathf.Deg2Rad;
        Vector2 movement = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians))
            * (speed * Time.unscaledDeltaTime);

        for (int i = 0; i < activeCount; i++)
        {
            PatternItem item = items[i];
            item.position += movement;

            if (!scrollBounds.Contains(item.position))
            {
                item.position = new Vector2(
                    scrollBounds.xMin + Mathf.Repeat(item.position.x - scrollBounds.xMin, scrollBounds.width),
                    scrollBounds.yMin + Mathf.Repeat(item.position.y - scrollBounds.yMin, scrollBounds.height));
                RandomizeAppearance(item);
            }

            item.rectTransform.anchoredPosition = item.position + item.jitter - viewportRect.min;
        }
    }

    private void RebuildLayout(Rect rect)
    {
        layoutDirty = false;
        viewportRect = rect;
        availablePatterns.Clear();
        if (patterns != null)
        {
            foreach (Sprite pattern in patterns)
            {
                if (pattern != null) availablePatterns.Add(pattern);
            }
        }

        activeCount = 0;
        if (availablePatterns.Count > 0 && rect.width > 0f && rect.height > 0f)
        {
            float cellSize = Mathf.Max(32f, spacing);
            // Leave room for jitter and the corners of a rotated image at both wrap edges.
            float padding = cellSize * 0.22f + Mathf.Max(1f, sizeRange.x, sizeRange.y) * 0.71f;
            int columns = Mathf.CeilToInt((rect.width + 2f * padding) / cellSize) + 1;
            int rows = Mathf.CeilToInt((rect.height + 2f * padding) / cellSize) + 1;
            Vector2 origin = rect.min - Vector2.one * padding;
            scrollBounds = new Rect(origin, new Vector2(columns * cellSize, rows * cellSize));

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    PatternItem item = GetItem(activeCount++);
                    item.position = origin + new Vector2(x, y) * cellSize;
                    RandomizeAppearance(item);
                    item.rectTransform.anchoredPosition = item.position + item.jitter - rect.min;
                    item.image.gameObject.SetActive(true);
                }
            }
        }

        for (int i = activeCount; i < items.Count; i++) items[i].image.gameObject.SetActive(false);
    }

    private PatternItem GetItem(int index)
    {
        if (index < items.Count) return items[index];

        var imageObject = new GameObject("Pattern", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.layer = gameObject.layer;
        Image image = imageObject.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        RectTransform rectTransform = image.rectTransform;
        rectTransform.SetParent(viewport, false);
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.zero;

        var item = new PatternItem { image = image, rectTransform = rectTransform };
        items.Add(item);
        return item;
    }

    private void RandomizeAppearance(PatternItem item)
    {
        item.image.sprite = availablePatterns[random.Next(availablePatterns.Count)];
        float maxJitter = Mathf.Max(32f, spacing) * 0.22f;
        item.jitter = new Vector2(RandomRange(-maxJitter, maxJitter), RandomRange(-maxJitter, maxJitter));
        float size = Mathf.Max(1f, RandomRange(sizeRange.x, sizeRange.y));
        item.rectTransform.sizeDelta = new Vector2(size, size);
        item.rectTransform.localRotation = Quaternion.Euler(0f, 0f, RandomRange(-25f, 25f));
    }

    private float RandomRange(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
}
