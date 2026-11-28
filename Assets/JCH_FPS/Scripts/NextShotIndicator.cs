// 11/28 - 크로스헤어 밑 "다음 탄" 표시 줄
// 다음에 나갈 탄이 일반탄이면 흰색, 특수탄이면 그 퍽의 special.color.
// 특수 공격 여러 개가 같은 발에서 겹치면 줄을 칸으로 나눠 각 색을 표시 (왼쪽부터 먼저 얻은 퍽)
// 줄의 크기/위치는 이 오브젝트의 RectTransform 그대로 사용 (씬뷰에서 Rect Tool로 조절 가능)
// 씬에 없으면 PlayerMove가 Player 안의 Crosshair 밑에 자동 생성
// 11/28 - 이 오브젝트에 흰색 Image를 붙여 편집 중에도 씬뷰/Game 창에 실제 줄이 보이게 함 (Gizmos 설정과 무관)
//         게임이 시작되면 이 Image는 끄고 색 칸(Segment)으로 대신 그림
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))] // 11/28 - 편집 중 미리보기용 흰 줄
public class NextShotIndicator : MonoBehaviour
{
    [SerializeField] private Color normalColor = Color.white;  // 일반탄 색
    [SerializeField] private float segmentGap = 2f;            // 색이 여러 개일 때 칸 사이 간격(px)

    private SpecialAttackController specials;
    private readonly List<Image> segments = new List<Image>();
    private readonly List<Color> colorBuffer = new List<Color>();

    // 11/28 - 게임 시작 시 미리보기용 Image를 끄고, 색 칸이 대신 그려지게 함
    private void Awake()
    {
        if (!Application.isPlaying) return;

        Image preview = GetComponent<Image>();
        if (preview != null) preview.enabled = false;
    }

    // 11/28 - 인스펙터에서 일반탄 색을 바꾸면 편집 중 미리보기 줄 색도 맞춤
    private void OnValidate()
    {
        Image preview = GetComponent<Image>();
        if (preview != null && !Application.isPlaying)
        {
            preview.color = normalColor;
            preview.raycastTarget = false;
        }
    }

    // 씬에 없을 때 크로스헤어 가운데에서 30px 아래에 40 x 4 크기로 생성
    public static NextShotIndicator Create(RectTransform crosshair)
    {
        var rect = new GameObject("NextShotIndicator", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(crosshair, false);
        SetDefaultRect(rect);
        return rect.gameObject.AddComponent<NextShotIndicator>();
    }

    public static void SetDefaultRect(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -30f);
        rect.sizeDelta = new Vector2(40f, 4f);
    }

    public void SetSpecialSource(SpecialAttackController controller)
    {
        specials = controller;
    }

    private void Update()
    {
        colorBuffer.Clear();
        if (specials != null) specials.GetSpecialColorsForShot(0, colorBuffer);
        if (colorBuffer.Count == 0) colorBuffer.Add(normalColor);

        int count = colorBuffer.Count;
        while (segments.Count < count) segments.Add(CreateSegment());

        float halfGap = count > 1 ? segmentGap * 0.5f : 0f;
        for (int i = 0; i < segments.Count; i++)
        {
            Image segment = segments[i];
            bool active = i < count;
            if (segment.gameObject.activeSelf != active) segment.gameObject.SetActive(active);
            if (!active) continue;

            // 줄 전체를 count칸으로 나눔 (가장자리 칸은 바깥쪽 간격 없음)
            RectTransform r = segment.rectTransform;
            r.anchorMin = new Vector2((float)i / count, 0f);
            r.anchorMax = new Vector2((float)(i + 1) / count, 1f);
            r.offsetMin = new Vector2(i > 0 ? halfGap : 0f, 0f);
            r.offsetMax = new Vector2(i < count - 1 ? -halfGap : 0f, 0f);

            segment.color = colorBuffer[i];
        }
    }

    private Image CreateSegment()
    {
        var rect = new GameObject("Segment", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        Image image = rect.gameObject.AddComponent<Image>(); // 스프라이트 없음 = 단색 사각형
        image.raycastTarget = false;
        return image;
    }

    // 11/28 - 기즈모 미리보기 삭제 (실제 Image로 대체)
}
