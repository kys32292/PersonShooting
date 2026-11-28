// 11/28 - 탄환 UI: 숫자 대신 세로로 선 총알 이미지를 나열
// - 한 줄에 perRow(10)발, 넘치면 뒷줄에 배치 (뒷줄일수록 어둡고 뒤에 그려짐)
// - 11/28 - 뒷줄은 좌우로 번갈아 엇갈리는 지그재그(복열 탄창처럼), 최대 maxRows(5)줄까지만 표시하고 넘치는 탄은 "+N"
// - 왼쪽 끝 총알이 다음에 발사될 총알. 발사하면 위로 튀어 올라 회전하며 사라지고, 나머지가 한 칸씩 밀려옴
// - 특수 공격이 나갈 총알은 해당 퍽 색으로 표시 (11/28 - 여러 개가 겹치면 위에서 아래로 층층이 나눠 표시)
// - 재장전 중에는 빈 칸에 한 발씩 채워지며 "Reloading..." 표시
// 11/28 - 씬에 놓는 오브젝트로 변경: Tools/HUD/Add Ammo Magazine UI 메뉴로 BottomRight_Ammo 안에 만들고,
//         씬뷰에서 오브젝트를 드래그해 위치 조절 (총알 칸이 노란 윤곽선으로 미리 보임). 설정은 이 컴포넌트 인스펙터에서 조절
//         씬에 없으면 PlayerMove가 예전처럼 BottomRight_Ammo 안에 자동 생성
//         플레이 중에 크기/간격 등을 바꾸면 바로 반영됨
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 11/28 - 탄환 UI 설정 (AmmoMagazineUI 인스펙터에 표시됨)
[System.Serializable]
public class AmmoMagazineSettings
{
    [Header("총알 이미지 (비워두면 코드로 그린 총알 사용)")]
    public Sprite bulletSprite;
    public Vector2 bulletSize = new Vector2(16f, 48f);             // 11/28 - 1.6배로 키움 (기존 10 x 30)

    [Header("배치")]
    public int perRow = 10;
    public float spacing = 21f;                                     // 같은 줄 총알 간격 (11/28 - 1.6배)
    [Tooltip("x: 홀수 줄이 옆으로 엇갈리는 거리 / y: 줄마다 올라가는 높이 (지그재그)")]
    public Vector2 rowOffset = new Vector2(10f, 14f);               // 11/28 - 1.6배
    public int maxRows = 5;                                         // 이 줄 수까지만 표시, 나머지는 "+N"
    // 11/28 - 위치(position) 항목 삭제: 이제 씬뷰에서 오브젝트를 직접 옮겨서 조절

    [Header("색")]
    public Color normalColor = new Color(0.86f, 0.68f, 0.28f, 1f); // 황동색
    public Color emptySlotColor = new Color(1f, 1f, 1f, 0.12f);
    public float rowDarken = 0.15f;  // 뒷줄 한 줄마다 어두워지는 정도
    public float minBrightness = 0.4f;

    [Header("움직임")]
    public float slideSpeed = 14f;        // 한 칸씩 밀려가는 속도
    public float ejectUpSpeed = 260f;     // 튀어 오르는 초기 속도 (px/s)
    public float ejectSideSpeed = 60f;    // 옆으로 튀는 속도 범위
    public float ejectGravity = 900f;
    public float ejectSpin = 720f;        // 초당 회전 각도
    public float ejectDuration = 0.45f;
    public float popInDuration = 0.12f;   // 재장전으로 채워질 때 커지는 시간

    [Header("글자")]
    public string reloadingText = "Reloading...";
    public float reloadingFontSize = 22f;
}

[ExecuteAlways] // 11/28 - 편집 중에도 실제 총알 이미지 미리보기를 그리기 위해
public class AmmoMagazineUI : MonoBehaviour
{
    // 11/28 - 설정을 이 컴포넌트에 저장 (씬에 놓인 오브젝트의 인스펙터에서 조절)
    [SerializeField] private AmmoMagazineSettings settings = new AmmoMagazineSettings();

    [Header("씬뷰 미리보기")]
    [Tooltip("씬뷰에서 윤곽선으로 미리 보여줄 총알 수 (실제 게임에는 영향 없음)")]
    [SerializeField] private int previewAmmo = 50;

    private Sprite bulletSprite => settings.bulletSprite;
    private Vector2 bulletSize => settings.bulletSize;
    private int perRow => Mathf.Max(1, settings.perRow);
    private float spacing => settings.spacing;
    private Vector2 rowOffset => settings.rowOffset;
    private int maxRows => Mathf.Max(1, settings.maxRows);
    private Color normalColor => settings.normalColor;
    private Color emptySlotColor => settings.emptySlotColor;
    private float rowDarken => settings.rowDarken;
    private float minBrightness => settings.minBrightness;
    private float slideSpeed => settings.slideSpeed;
    private float ejectUpSpeed => settings.ejectUpSpeed;
    private float ejectSideSpeed => settings.ejectSideSpeed;
    private float ejectGravity => settings.ejectGravity;
    private float ejectSpin => settings.ejectSpin;
    private float ejectDuration => settings.ejectDuration;
    private float popInDuration => settings.popInDuration;
    private string reloadingText => settings.reloadingText;
    private float reloadingFontSize => settings.reloadingFontSize;

    // 11/28 - 플레이 중 배치 관련 값이 바뀌었는지 확인하기 위한 이전 값
    private Sprite lastSprite;
    private Vector2 lastBulletSize;
    private int lastPerRow;
    private float lastSpacing;
    private Vector2 lastRowOffset;
    private int lastMaxRows;
    private float lastFontSize;
    private string lastReloadingText;

    private class BulletView
    {
        public RectTransform rect;
        public Image baseImage;
        public readonly List<Image> stripes = new List<Image>();
        public float popIn; // 0 -> 1
    }

    private class EjectingBullet
    {
        public RectTransform rect;
        public Vector2 velocity;
        public float spin;
        public float time;
        public Graphic[] graphics;
    }

    private RectTransform root;
    private RectTransform slotLayer;
    private readonly List<RectTransform> rowLayers = new List<RectTransform>();
    private RectTransform ejectLayer;
    private TextMeshProUGUI reloadLabel;
    private TextMeshProUGUI overflowLabel; // 11/28 - 표시 줄 수를 넘는 탄 수 "+N"

    private readonly List<BulletView> bullets = new List<BulletView>();   // 0 = 다음에 발사될 총알
    private readonly List<Image> slotImages = new List<Image>();
    private readonly List<EjectingBullet> ejecting = new List<EjectingBullet>();
    private readonly List<Color> colorBuffer = new List<Color>();

    private SpecialAttackController specials;
    private int magazineSize = -1;
    private bool initialized = false;

    private static Sprite defaultBulletSprite;

    // 씬에 AmmoMagazineUI가 없을 때 PlayerMove가 쓰는 예비 생성 (BottomRight_Ammo 오른쪽 아래에서 60px 위)
    public static AmmoMagazineUI Create(RectTransform container, TMP_FontAsset font)
    {
        var go = new GameObject("AmmoMagazineUI", typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(container, false);
        SetDefaultRect(rect);

        AmmoMagazineUI ui = go.AddComponent<AmmoMagazineUI>();
        ui.Setup(font);
        return ui;
    }

    // 11/28 - 메뉴/예비 생성 시 기본 위치: 부모의 오른쪽 아래 기준, 위쪽으로 60px
    public static void SetDefaultRect(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(0f, 60f);
    }

    // 11/28 - 씬에 놓인 오브젝트는 PlayerMove.Start에서 이걸 호출해 시작 (위치/앵커는 씬에서 정한 그대로 사용)
    public void Setup(TMP_FontAsset font)
    {
        if (initialized) return;
        Init((RectTransform)transform, font);
    }

    private void Init(RectTransform rect, TMP_FontAsset font)
    {
        root = rect;

        DestroyPreview(); // 11/28 - 편집용 미리보기가 남아 있으면 제거

        slotLayer = CreateLayer("Slots");

        // 재장전 글자 (총알 위쪽)
        var labelRect = new GameObject("ReloadingText", typeof(RectTransform)).GetComponent<RectTransform>();
        labelRect.SetParent(root, false);
        labelRect.anchorMin = labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(1f, 0f);
        labelRect.anchoredPosition = new Vector2(0f, 6f);
        labelRect.sizeDelta = new Vector2(260f, 30f);
        reloadLabel = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) reloadLabel.font = font;
        reloadLabel.text = reloadingText;
        reloadLabel.fontSize = reloadingFontSize;
        reloadLabel.alignment = TextAlignmentOptions.BottomRight;
        reloadLabel.enableWordWrapping = false;
        reloadLabel.raycastTarget = false;
        reloadLabel.gameObject.SetActive(false);

        // 11/28 - 넘치는 탄 수 "+N" (맨 뒷줄 오른쪽 옆)
        var overflowRect = new GameObject("OverflowText", typeof(RectTransform)).GetComponent<RectTransform>();
        overflowRect.SetParent(root, false);
        overflowRect.anchorMin = overflowRect.anchorMax = new Vector2(1f, 1f);
        overflowRect.pivot = new Vector2(0f, 1f);
        overflowRect.anchoredPosition = new Vector2(4f, 0f);
        overflowRect.sizeDelta = new Vector2(60f, 24f);
        overflowLabel = overflowRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) overflowLabel.font = font;
        overflowLabel.fontSize = reloadingFontSize * 0.8f;
        overflowLabel.color = normalColor;
        overflowLabel.alignment = TextAlignmentOptions.TopLeft;
        overflowLabel.enableWordWrapping = false;
        overflowLabel.raycastTarget = false;
        overflowLabel.gameObject.SetActive(false);

        RememberLayout();
        initialized = true;
    }

    // 11/28 - 플레이 중 인스펙터에서 크기/위치/배치 값을 바꾸면 바로 다시 배치 ------------

    private void RememberLayout()
    {
        lastSprite = bulletSprite;
        lastBulletSize = bulletSize;
        lastPerRow = perRow;
        lastSpacing = spacing;
        lastRowOffset = rowOffset;
        lastMaxRows = maxRows;
        lastFontSize = reloadingFontSize;
        lastReloadingText = reloadingText;
    }

    private bool LayoutChanged()
    {
        return lastSprite != bulletSprite || lastBulletSize != bulletSize || lastPerRow != perRow
            || !Mathf.Approximately(lastSpacing, spacing) || lastRowOffset != rowOffset || lastMaxRows != maxRows
            || !Mathf.Approximately(lastFontSize, reloadingFontSize)
            || lastReloadingText != reloadingText;
    }

    private void ApplyLayoutChange()
    {
        RememberLayout();

        reloadLabel.text = reloadingText;
        reloadLabel.fontSize = reloadingFontSize;
        overflowLabel.fontSize = reloadingFontSize * 0.8f;

        Sprite sprite = bulletSprite != null ? bulletSprite : GetDefaultBulletSprite();
        foreach (Image slot in slotImages)
        {
            slot.sprite = sprite;
            slot.rectTransform.sizeDelta = bulletSize;
        }
        foreach (BulletView bullet in bullets)
        {
            bullet.baseImage.sprite = sprite;
            bullet.rect.sizeDelta = bulletSize;
            foreach (Image stripe in bullet.stripes) stripe.sprite = sprite;
        }

        if (magazineSize > 0) RebuildLayout();
    }

    public void SetSpecialSource(SpecialAttackController controller)
    {
        specials = controller;
    }

    // PlayerMove가 매 프레임 호출. reloadProgress는 0~1
    public void SetAmmo(int current, int magazine, bool reloading, float reloadProgress)
    {
        if (!initialized) return;

        if (magazine != magazineSize)
        {
            magazineSize = Mathf.Max(1, magazine);
            RebuildLayout();
        }

        // 재장전 중에는 남은 탄 + 진행도만큼 한 발씩 채워 보여줌
        int target = current;
        if (reloading)
        {
            target = current + Mathf.FloorToInt(Mathf.Clamp01(reloadProgress) * (magazineSize - current));
        }
        target = Mathf.Clamp(target, 0, magazineSize);

        // 11/28 - 최대 maxRows줄까지만 그리고, 넘치는 탄은 "+N"으로 표시
        int visible = Mathf.Min(target, DisplayCapacity);
        int hidden = target - visible;

        while (bullets.Count > visible) RemoveBullet(bullets.Count - 1);   // 뒤에서부터 제거 (탄창이 줄어든 경우)
        while (bullets.Count < visible) AddBullet(reloading); // 뒤에 추가 (재장전으로 채워질 때만 커지는 연출)

        bool showOverflow = hidden > 0;
        if (overflowLabel.gameObject.activeSelf != showOverflow) overflowLabel.gameObject.SetActive(showOverflow);
        if (showOverflow) overflowLabel.text = "+" + hidden;

        if (reloadLabel.gameObject.activeSelf != reloading) reloadLabel.gameObject.SetActive(reloading);
    }

    // 발사 시 PlayerMove가 호출: 맨 앞(왼쪽 끝) 총알이 위로 튀어 오름
    public void Eject()
    {
        if (bullets.Count == 0) return;

        BulletView bullet = bullets[0];
        bullets.RemoveAt(0);

        bullet.rect.SetParent(ejectLayer, true);
        bullet.rect.localScale = Vector3.one;

        ejecting.Add(new EjectingBullet
        {
            rect = bullet.rect,
            velocity = new Vector2(Random.Range(-ejectSideSpeed, ejectSideSpeed * 0.3f), ejectUpSpeed),
            spin = Random.Range(0.6f, 1f) * ejectSpin * (Random.value < 0.5f ? -1f : 1f),
            graphics = bullet.rect.GetComponentsInChildren<Graphic>()
        });
    }

    private void Update()
    {
        // 11/28 - 편집 중: 설정이 바뀌었으면 미리보기를 다시 그림
        if (!Application.isPlaying)
        {
            if (previewObject == null || PreviewChanged()) RefreshPreview();
            return;
        }

        if (!initialized) return;

        if (LayoutChanged()) ApplyLayoutChange(); // 11/28 - 인스펙터 변경 즉시 반영

        float dt = Time.unscaledDeltaTime;
        float slide = 1f - Mathf.Exp(-slideSpeed * dt);

        for (int i = 0; i < bullets.Count; i++)
        {
            BulletView bullet = bullets[i];
            int row = i / perRow;

            // 줄이 바뀌면 그 줄의 레이어로 옮겨 앞/뒤 그리는 순서를 맞춤
            RectTransform layer = rowLayers[Mathf.Min(row, rowLayers.Count - 1)];
            if (bullet.rect.parent != layer) bullet.rect.SetParent(layer, false);

            bullet.rect.anchoredPosition = Vector2.Lerp(bullet.rect.anchoredPosition, SlotPosition(i), slide);

            if (bullet.popIn < 1f)
            {
                bullet.popIn = Mathf.Min(1f, bullet.popIn + dt / Mathf.Max(0.01f, popInDuration));
                bullet.rect.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, bullet.popIn);
            }

            ApplyColors(bullet, i, RowBrightness(row));
        }

        UpdateEjecting(dt);
    }

    // 특수 공격 색 적용: 없으면 황동색, 1개면 그 색, 여러 개면 위에서 아래로 층층이 (11/28 - 좌우 -> 위아래로 변경)
    private void ApplyColors(BulletView bullet, int shotsAhead, float brightness)
    {
        colorBuffer.Clear();
        if (specials != null) specials.GetSpecialColorsForShot(shotsAhead, colorBuffer);

        Color baseColor = colorBuffer.Count > 0 ? colorBuffer[0] : normalColor;
        bullet.baseImage.color = Darken(baseColor, brightness);

        int stripeCount = Mathf.Max(0, colorBuffer.Count - 1);
        while (bullet.stripes.Count < stripeCount)
        {
            Image stripe = CreateBulletImage("Stripe", bullet.rect);
            stripe.type = Image.Type.Filled;
            stripe.fillMethod = Image.FillMethod.Vertical;          // 11/28 - 위아래로 나눔
            stripe.fillOrigin = (int)Image.OriginVertical.Bottom;
            bullet.stripes.Add(stripe);
        }

        for (int s = 0; s < bullet.stripes.Count; s++)
        {
            Image stripe = bullet.stripes[s];
            bool active = s < stripeCount;
            if (stripe.gameObject.activeSelf != active) stripe.gameObject.SetActive(active);
            if (!active) continue;

            // 11/28 - 아래부터 (n-1)/n, (n-2)/n ... 만큼 덮어서, 맨 위가 먼저 얻은 퍽 색이 되도록 층층이 나눔
            stripe.fillAmount = (float)(colorBuffer.Count - 1 - s) / colorBuffer.Count;
            stripe.color = Darken(colorBuffer[s + 1], brightness);
        }
    }

    private void UpdateEjecting(float dt)
    {
        for (int i = ejecting.Count - 1; i >= 0; i--)
        {
            EjectingBullet e = ejecting[i];
            e.time += dt;
            e.velocity.y -= ejectGravity * dt;
            e.rect.anchoredPosition += e.velocity * dt;
            e.rect.localRotation = Quaternion.Euler(0f, 0f, e.rect.localEulerAngles.z + e.spin * dt);

            float alpha = 1f - Mathf.Clamp01(e.time / ejectDuration);
            foreach (Graphic g in e.graphics)
            {
                if (g == null) continue;
                Color c = g.color;
                c.a = Mathf.Min(c.a, alpha);
                g.color = c;
            }

            if (e.time >= ejectDuration)
            {
                Destroy(e.rect.gameObject);
                ejecting.RemoveAt(i);
            }
        }
    }

    // 11/28 - 편집 중 미리보기 ----------------------------------------
    // 기즈모 윤곽선 대신, 플레이 전에도 실제 총알 이미지를 씬뷰/Game 창에 그려서 위치를 맞출 수 있게 함
    // 미리보기 오브젝트는 숨김 + 저장 안 됨(HideAndDontSave)이라 씬 파일에는 남지 않고, 게임 시작 시 제거됨
    private const string PreviewName = "__EditorPreview";
    private GameObject previewObject;
    private int previewKey;

    private int ComputePreviewKey()
    {
        unchecked
        {
            int h = previewAmmo;
            h = h * 31 + (bulletSprite != null ? bulletSprite.GetInstanceID() : 0);
            h = h * 31 + bulletSize.GetHashCode();
            h = h * 31 + perRow;
            h = h * 31 + spacing.GetHashCode();
            h = h * 31 + rowOffset.GetHashCode();
            h = h * 31 + maxRows;
            h = h * 31 + normalColor.GetHashCode();
            h = h * 31 + rowDarken.GetHashCode();
            h = h * 31 + minBrightness.GetHashCode();
            return h;
        }
    }

    private bool PreviewChanged() => previewKey != ComputePreviewKey();

    private void OnEnable()
    {
        if (!Application.isPlaying) RefreshPreview();
    }

    private void OnDisable()
    {
        // 편집 중 비활성화/삭제 시 정리 (게임 중에는 Init에서 정리하므로 건드리지 않음)
        if (!Application.isPlaying) DestroyPreview();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // OnValidate 안에서는 오브젝트를 만들 수 없어서 한 프레임 뒤에 다시 그림
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && !Application.isPlaying && isActiveAndEnabled) RefreshPreview();
        };
    }
#endif

    private void RefreshPreview()
    {
        DestroyPreview();

        RectTransform rect = transform as RectTransform;
        if (rect == null) return;

        previewKey = ComputePreviewKey();

        int count = Mathf.Clamp(previewAmmo, 1, maxRows * perRow);
        int rows = Mathf.CeilToInt(count / (float)perRow);
        int cols = Mathf.Min(perRow, count);
        Vector2 size = new Vector2((cols - 1) * spacing + bulletSize.x + (rows > 1 ? rowOffset.x : 0f),
                                   bulletSize.y + (rows - 1) * rowOffset.y);

        // RectTransform 사각형도 총알 묶음 크기에 맞춰서, 씬뷰의 Rect Tool 테두리가 실제 영역과 같게 함
        if (rect.sizeDelta != size) rect.sizeDelta = size;

        previewObject = new GameObject(PreviewName, typeof(RectTransform));
        previewObject.hideFlags = HideFlags.HideAndDontSave;
        var previewRect = (RectTransform)previewObject.transform;
        previewRect.SetParent(rect, false);
        previewRect.anchorMin = Vector2.zero;
        previewRect.anchorMax = Vector2.one;
        previewRect.offsetMin = previewRect.offsetMax = Vector2.zero;
        previewObject.layer = gameObject.layer;

        Sprite sprite = bulletSprite != null ? bulletSprite : GetDefaultBulletSprite();

        // 뒷줄부터 그려서 앞줄이 위에 보이도록
        for (int i = count - 1; i >= 0; i--)
        {
            var bulletRect = new GameObject("Bullet", typeof(RectTransform)).GetComponent<RectTransform>();
            bulletRect.gameObject.hideFlags = HideFlags.HideAndDontSave;
            bulletRect.SetParent(previewRect, false);
            bulletRect.anchorMin = bulletRect.anchorMax = Vector2.zero;
            bulletRect.pivot = new Vector2(0.5f, 0f);
            bulletRect.sizeDelta = bulletSize;
            bulletRect.anchoredPosition = SlotPosition(i);
            bulletRect.gameObject.layer = gameObject.layer;

            Image image = bulletRect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Darken(normalColor, RowBrightness(i / perRow));
            image.raycastTarget = false;
        }
    }

    private void DestroyPreview()
    {
        if (previewObject != null)
        {
            DestroyImmediate(previewObject);
            previewObject = null;
        }

        // 스크립트 재컴파일 등으로 참조를 잃은 미리보기도 정리
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name == PreviewName) DestroyImmediate(child.gameObject);
        }
    }

    // 배치 -------------------------------------------------------

    private Vector2 SlotPosition(int index)
    {
        int row = index / perRow;
        int col = index % perRow;
        // 11/28 - 지그재그: 홀수 줄만 옆으로 엇갈리게 (사선으로 계속 밀리던 방식에서 변경)
        float zigzag = (row % 2 == 1) ? rowOffset.x : 0f;
        return new Vector2(col * spacing + zigzag + bulletSize.x * 0.5f,
                           row * rowOffset.y);
    }

    // 11/28 - 화면에 그리는 최대 총알 수 (maxRows줄)
    private int DisplayCapacity => Mathf.Max(1, maxRows) * Mathf.Max(1, perRow);

    private int RowCount => Mathf.Clamp(Mathf.CeilToInt(Mathf.Min(magazineSize, DisplayCapacity) / (float)Mathf.Max(1, perRow)), 1, Mathf.Max(1, maxRows));

    private float RowBrightness(int row)
    {
        return Mathf.Max(minBrightness, 1f - rowDarken * row);
    }

    private void RebuildLayout()
    {
        int rows = RowCount;
        int cols = Mathf.Min(perRow, magazineSize);

        // 11/28 - 지그재그라 옆으로 엇갈리는 폭은 한 번만 더함
        root.sizeDelta = new Vector2((cols - 1) * spacing + bulletSize.x + (rows > 1 ? rowOffset.x : 0f),
                                     bulletSize.y + (rows - 1) * rowOffset.y);

        // 줄 레이어: 뒷줄이 먼저(뒤에) 그려지도록 역순으로 배치. 빈 칸 레이어는 가장 뒤
        while (rowLayers.Count < rows) rowLayers.Add(CreateLayer("Row" + rowLayers.Count));
        slotLayer.SetAsFirstSibling();
        for (int r = rowLayers.Count - 1; r >= 0; r--) rowLayers[r].SetAsLastSibling();

        if (ejectLayer == null) ejectLayer = CreateLayer("Eject");
        ejectLayer.SetAsLastSibling();
        if (reloadLabel != null) reloadLabel.transform.SetAsLastSibling();
        if (overflowLabel != null) overflowLabel.transform.SetAsLastSibling();

        // 빈 칸(어두운 윤곽) - 11/28: 표시하는 maxRows줄까지만
        int slotCount = Mathf.Min(magazineSize, DisplayCapacity);
        while (slotImages.Count < slotCount) slotImages.Add(CreateBulletImage("Slot", slotLayer));
        for (int i = 0; i < slotImages.Count; i++)
        {
            bool active = i < slotCount;
            slotImages[i].gameObject.SetActive(active);
            if (!active) continue;

            slotImages[i].rectTransform.anchoredPosition = SlotPosition(i);
            slotImages[i].color = emptySlotColor;
        }
    }

    private void AddBullet(bool popIn)
    {
        int index = bullets.Count;
        int row = index / perRow;

        var view = new BulletView();
        view.baseImage = CreateBulletImage("Bullet", rowLayers[Mathf.Min(row, rowLayers.Count - 1)]);
        view.rect = view.baseImage.rectTransform;
        view.rect.anchoredPosition = SlotPosition(index);
        view.popIn = popIn ? 0f : 1f;
        view.rect.localScale = Vector3.one * (popIn ? 0.3f : 1f);

        bullets.Add(view);
    }

    private void RemoveBullet(int index)
    {
        Destroy(bullets[index].rect.gameObject);
        bullets.RemoveAt(index);
    }

    private RectTransform CreateLayer(string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(root, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private Image CreateBulletImage(string name, RectTransform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);

        // 줄무늬는 부모 총알을 꽉 채우고, 그 외에는 왼쪽 아래 기준으로 위치를 잡음
        if (name == "Stripe")
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        else
        {
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = bulletSize;
        }

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = bulletSprite != null ? bulletSprite : GetDefaultBulletSprite();
        image.raycastTarget = false;
        return image;
    }

    private static Color Darken(Color c, float brightness)
    {
        return new Color(c.r * brightness, c.g * brightness, c.b * brightness, c.a);
    }

    // 세로로 선 총알 (아래: 탄피, 위: 뾰족한 탄두). 흰색으로 그려서 색을 입힐 수 있게 함
    private static Sprite GetDefaultBulletSprite()
    {
        if (defaultBulletSprite != null) return defaultBulletSprite;

        const int w = 16;
        const int h = 48;
        const int caseTop = 30;   // 탄피 높이
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float cx = Mathf.Abs(x + 0.5f - w * 0.5f); // 가운데로부터 거리
                float halfWidth;
                float shade = 1f;

                if (y < 3) { halfWidth = w * 0.5f; shade = 0.75f; }                 // 탄피 바닥 테두리
                else if (y < caseTop) { halfWidth = w * 0.5f - 1.5f; }              // 탄피
                else if (y < caseTop + 2) { halfWidth = w * 0.5f - 2f; shade = 0.7f; } // 탄피와 탄두 경계
                else
                {
                    // 탄두: 위로 갈수록 둥글게 좁아짐
                    float t = (y - (caseTop + 2)) / (float)(h - caseTop - 2);
                    halfWidth = (w * 0.5f - 2f) * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
                    shade = 0.9f;
                }

                float alpha = Mathf.Clamp01(halfWidth - cx + 0.5f);
                // 왼쪽을 살짝 밝게 해서 입체감
                float light = Mathf.Lerp(1f, 0.8f, (x + 0.5f) / w);
                float v = shade * light;
                tex.SetPixel(x, y, new Color(v, v, v, alpha));
            }
        }
        tex.Apply();

        defaultBulletSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 100f);
        return defaultBulletSprite;
    }
}
