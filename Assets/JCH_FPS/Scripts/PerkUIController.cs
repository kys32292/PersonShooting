// 11/09 - 파일 인코딩 CP949 -> UTF-8 변환 (한글 주석 깨짐 해결)
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PerkUIController : MonoBehaviour
{
    // 2026-12-01: 이전 설명 누락 수정. 이름·설명을 버튼과 같은 카드 순서로 연결하며 Main/PlayerTestScene의 세 슬롯에 지정합니다.
    [Header("퍽 선택 / 카드 표시 연결")]
    [SerializeField, InspectorName("선택 화면 패널")] private GameObject uiPanel;
    [SerializeField, InspectorName("선택 카드 버튼")] private List<Button> perkButtons;
    [SerializeField, InspectorName("카드 이름 텍스트"), Tooltip("선택 카드 버튼과 같은 순서로 연결합니다.")]
    private List<TextMeshProUGUI> perkNameTexts;
    [SerializeField, InspectorName("카드 설명 텍스트"), Tooltip("각 카드의 PerkDescription 텍스트를 버튼과 같은 순서로 연결합니다. 첫 획득과 일반 능력치 퍽은 데이터 설명, 이미 획득한 특수 공격 퍽은 해당 공격의 데미지 증가 안내를 표시합니다.")]
    private List<TextMeshProUGUI> perkDescriptionTexts = new List<TextMeshProUGUI>();

    // 2026-10-21: used by PauseMenuController to block ESC pause while perk selection is open
    public bool IsOpen => uiPanel != null && uiPanel.activeSelf;

    public void DisplayPerks(List<PerkData> perks)
    {
        uiPanel.SetActive(true);
        UISorting.BringToFront(uiPanel, UISorting.PerkOrder); // 2026-11-25: 경험치 팝업보다 위에 그리기

        if(GameManager.Instance != null)
        {
            GameManager.Instance.isPaused = true;
        }

        for (int i = 0; i < perkButtons.Count; i++)
        {
            if (i < perks.Count)
            {
                perkButtons[i].gameObject.SetActive(true);

                PerkData perk = perks[i];
                Button selectedButton = perkButtons[i];
                perkNameTexts[i].text = perk.perkName;
                // 2026-12-01: 매번 현재 보유 상태로 설명을 갱신합니다. 원본 데이터는 보존하며 빈 설명은 이전 글자를 지웁니다.
                if (i < perkDescriptionTexts.Count && perkDescriptionTexts[i] != null)
                    perkDescriptionTexts[i].text = GetPerkDescription(perk);

                // 버튼 클릭 이벤트 리스너 재설정
                perkButtons[i].onClick.RemoveAllListeners();
                perkButtons[i].onClick.AddListener(() =>
                {
                    // 2026-11-09: 선택창이 닫히기 전에 카드 복사본을 VFX로 넘깁니다. 강화 적용은 기존 흐름을 유지합니다.
                    // 2026-11-30: 카드 선택 클릭음은 UI 위치와 관계없이 2D로 재생합니다.
                    PesonShooting.SFX.SfxService.Play(PesonShooting.SFX.SfxId.UiClick);
                    PesonShooting.VFX.PerkAbsorbVfx.Play(selectedButton);
                    GameManager.Instance.SelectPerk(perk);
                });
            }
            else
            {
                perkButtons[i].gameObject.SetActive(false);
            }
        }
    }

    // 2026-12-01: 특수탄·화염의 고리를 이미 선택했다면 재획득 시 피해 강화 문구를 표시합니다.
    // 2026-12-01: 실제 강화 로직(AddOrUpgrade)과 같은 PerkData 에셋을 기준으로 확인해, 같은 종류의 다른 퍽을 중복 획득으로 오인하지 않습니다.
    private static string GetPerkDescription(PerkData perk)
    {
        if (perk == null) return string.Empty;

        GameManager manager = GameManager.Instance;
        if (perk.perkType != PerkType.None && manager != null)
        {
            foreach (PerkData selectedPerk in manager.SelectedPerks)
            {
                if (selectedPerk == perk)
                    return $"{perk.perkName}의 데미지를 증가 시킵니다.";
            }
        }

        // 2026-12-01: 처음 보는 특수 공격과 일반 능력치 퍽은 기존 데이터 설명을 그대로 표시합니다.
        return perk.description ?? string.Empty;
    }

    public void CloseUI()
    {
        uiPanel.SetActive(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.isPaused = false;
        }
    }
}
